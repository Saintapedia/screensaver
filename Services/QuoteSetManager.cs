// Services/QuoteSetManager.cs
// Central coordinator: loads local + GitHub quote sets and serves random quotes.
using System.Text;
using QuoteScreensaver.Models;

namespace QuoteScreensaver.Services;

/// <summary>
/// Manages all loaded <see cref="QuoteSet"/>s and provides random quote selection.
/// Initialization is asynchronous (GitHub loading), but built-in defaults are
/// available immediately so the screensaver never starts blank.
///
/// The built-in quotes are a fallback: they are shown only while no other enabled
/// set has quotes. Quotes that appear in more than one set are shown once.
/// </summary>
public sealed class QuoteSetManager
{
    private const int MaxHistory = 50;

    private readonly AppSettings _settings;
    private readonly LocalQuoteLoader _localLoader = new();
    private readonly GitHubQuoteLoader _githubLoader;

    private readonly List<QuoteSet> _sets = new();
    private readonly List<Quote> _allQuotes = new();
    private readonly List<int> _shuffledIndices = new();
    private int _shufflePos = 0;

    // History holds the quotes themselves, not positions in _allQuotes, so it
    // stays correct when the pool is rebuilt (GitHub load finishing, 'R' reload).
    private readonly List<Quote[]> _history = new();
    private int _historyPos = -1;

    // Thread-safety for background GitHub refresh
    private readonly object _lock = new();

    public QuoteSetManager(AppSettings settings, SettingsManager settingsManager,
                           GitHubQuoteLoader? githubLoader = null)
    {
        _settings = settings;
        _githubLoader = githubLoader ?? new GitHubQuoteLoader(settingsManager.CacheDirectory);
    }

    /// <summary>
    /// Raised whenever the list of loaded sets changes. May fire on a background
    /// thread — UI subscribers must marshal to their own thread.
    /// </summary>
    public event EventHandler? SetsChanged;

    /// <summary>
    /// Returns all currently loaded <see cref="QuoteSet"/>s (thread-safe snapshot).
    /// </summary>
    public IReadOnlyList<QuoteSet> Sets
    {
        get { lock (_lock) { return _sets.ToArray(); } }
    }

    /// <summary>Number of distinct quotes currently in rotation.</summary>
    public int TotalQuotes
    {
        get { lock (_lock) { return _allQuotes.Count; } }
    }

    // ── Initialization ────────────────────────────────────────────────────────

    /// <summary>
    /// Loads local quotes synchronously (instant), then starts a background
    /// task to load GitHub quotes. The screensaver can start as soon as this
    /// returns — GitHub quotes will merge in when available.
    /// </summary>
    public void InitializeSync()
    {
        LoadImmediateSources();

        if (_settings.SourceMode != QuoteSourceMode.Local)
            _ = LoadGitHubAsync(EffectiveGitHubUrl);
    }

    /// <summary>
    /// Loads every source and waits for GitHub to finish. Uses the cache when it is fresh.
    /// </summary>
    public async Task InitializeAsync()
    {
        LoadImmediateSources();

        if (_settings.SourceMode != QuoteSourceMode.Local)
            await LoadGitHubAsync(EffectiveGitHubUrl);
    }

    /// <summary>Forces a full reload of all sources (used by 'R' keyboard shortcut).</summary>
    public async Task ReloadAsync()
    {
        lock (_lock) { _sets.Clear(); }

        LoadImmediateSources();

        if (_settings.SourceMode != QuoteSourceMode.Local)
            await LoadGitHubAsync(EffectiveGitHubUrl, forceRefresh: true);
    }

    /// <summary>Re-applies the enabled-set filter after settings changed.</summary>
    public void RefreshEnabledSets()
    {
        lock (_lock) { RebuildQuoteList(); }
    }

    private string EffectiveGitHubUrl =>
        string.IsNullOrWhiteSpace(_settings.GitHubUrl) ? AppSettings.DefaultGitHubUrl : _settings.GitHubUrl;

    // ── Quote selection ───────────────────────────────────────────────────────

    /// <summary>
    /// Picks <paramref name="count"/> distinct random quotes for the next display group.
    /// Uses a shuffle-bag to avoid immediate repeats.
    /// </summary>
    public Quote[] NextGroup(int count)
    {
        lock (_lock)
        {
            if (_allQuotes.Count == 0) return Array.Empty<Quote>();

            // Stepping forward again after going back replays what was already shown.
            if (_historyPos >= 0 && _historyPos < _history.Count - 1)
                return (Quote[])_history[++_historyPos].Clone();

            count = Math.Min(count, _allQuotes.Count);
            var group = PickDistinct(count).ToArray();

            _history.Add(group);
            if (_history.Count > MaxHistory) _history.RemoveAt(0);
            _historyPos = _history.Count - 1;

            return (Quote[])group.Clone();
        }
    }

    /// <summary>
    /// Returns the previous group from history, or null if nothing has been shown yet.
    /// At the start of history it returns the first group again.
    /// </summary>
    public Quote[]? PreviousGroup()
    {
        lock (_lock)
        {
            if (_historyPos < 0 || _history.Count == 0) return null;
            if (_historyPos > 0) _historyPos--;
            return (Quote[])_history[_historyPos].Clone();
        }
    }

    // ── Private loading ───────────────────────────────────────────────────────

    private void LoadImmediateSources()
    {
        // Built-in defaults first so there is always something to show
        MergeSets(new[]
        {
            new QuoteSet
            {
                Name       = BuiltInSetName,
                SourcePath = "(built-in)",
                Origin     = QuoteSetOrigin.BuiltIn,
                Quotes     = BuiltInQuotes,
                LoadedAt   = DateTime.UtcNow,
            }
        });

        if (_settings.SourceMode != QuoteSourceMode.GitHub &&
            !string.IsNullOrWhiteSpace(_settings.LocalQuotesFolder))
        {
            MergeSets(_localLoader.LoadFromFolder(_settings.LocalQuotesFolder));
        }
    }

    private async Task LoadGitHubAsync(string url, bool forceRefresh = false)
    {
        try
        {
            var sets = await _githubLoader.LoadAsync(url, _settings.CacheRefresh, forceRefresh);
            MergeSets(sets);
        }
        catch (Exception ex)
        {
            Log.Error("QuoteSetManager", "GitHub load error", ex);
        }
    }

    private void MergeSets(IReadOnlyList<QuoteSet> sets)
    {
        bool changed = false;
        lock (_lock)
        {
            foreach (var set in sets)
            {
                if (set.IsEmpty) continue;

                // Replace an existing set with the same identity when reloading
                var existing = _sets.FindIndex(s => s.Id == set.Id);
                if (existing >= 0) _sets[existing] = set;
                else               _sets.Add(set);
                changed = true;
            }
            if (changed) RebuildQuoteList();
        }

        if (changed) SetsChanged?.Invoke(this, EventArgs.Empty);
    }

    private void RebuildQuoteList()
    {
        // Must be called while holding _lock
        _allQuotes.Clear();
        var seen = new HashSet<string>(StringComparer.Ordinal);

        void AddSet(QuoteSet set)
        {
            foreach (var q in set.Quotes)
                if (seen.Add(DedupKey(q.Text))) _allQuotes.Add(q);
        }

        var enabled = _sets.Where(_settings.IsSetEnabled).ToList();

        foreach (var set in enabled.Where(s => s.Origin != QuoteSetOrigin.BuiltIn))
            AddSet(set);

        // Built-ins are a fallback: used only when nothing else supplied a quote.
        // If the filter excludes every loaded set, they still keep the screen from going blank.
        if (_allQuotes.Count == 0)
        {
            foreach (var set in _sets.Where(s => s.Origin == QuoteSetOrigin.BuiltIn))
                AddSet(set);
        }

        Reshuffle();
    }

    /// <summary>
    /// Key for spotting the same quote in two sets: letters and digits only,
    /// lower-cased, so punctuation and spacing differences do not matter.
    /// </summary>
    internal static string DedupKey(string text)
    {
        var sb = new StringBuilder(text.Length);
        foreach (char c in text)
            if (char.IsLetterOrDigit(c)) sb.Append(char.ToLowerInvariant(c));
        return sb.ToString();
    }

    private void Reshuffle()
    {
        _shuffledIndices.Clear();
        _shuffledIndices.AddRange(Enumerable.Range(0, _allQuotes.Count));
        var rng = Random.Shared;
        for (int i = _shuffledIndices.Count - 1; i > 0; i--)
        {
            int j = rng.Next(i + 1);
            (_shuffledIndices[i], _shuffledIndices[j]) = (_shuffledIndices[j], _shuffledIndices[i]);
        }
        _shufflePos = 0;
    }

    private List<Quote> PickDistinct(int count)
    {
        var result = new List<Quote>(count);
        var usedIndices = new HashSet<int>();

        for (int attempt = 0; attempt < _allQuotes.Count * 2 && result.Count < count; attempt++)
        {
            if (_shufflePos >= _shuffledIndices.Count) Reshuffle();
            int idx = _shuffledIndices[_shufflePos++];
            if (usedIndices.Add(idx)) result.Add(_allQuotes[idx]);
        }

        return result;
    }

    // ── Built-in default quotes (Catholic Saints — offline fallback) ──────────
    // Shown only when no other source has quotes (first run with no network).
    // Kept to quotes with a traceable source or a long-standing attribution;
    // the full pack loads from DefaultGitHubUrl.

    public const string BuiltInSetName = "Catholic Saints (built-in)";

    private static Quote B(string text, string author, string source = "") =>
        new() { Text = text, Author = author, Source = source, SourceName = BuiltInSetName };

    internal static readonly IReadOnlyList<Quote> BuiltInQuotes = new[]
    {
        B("You have made us for Yourself, O Lord, and our heart is restless until it rests in You.", "St. Augustine", "Confessions I.1"),
        B("Late have I loved You, O Beauty ever ancient, ever new.", "St. Augustine", "Confessions X.27"),
        B("Faith is to believe what you do not see. The reward of faith is to see what you believe.", "St. Augustine", "Sermon 43"),
        B("Christ be with me, Christ within me, Christ behind me, Christ before me.", "St. Patrick", "St. Patrick's Breastplate"),
        B("The measure of love is to love without measure.", "St. Bernard of Clairvaux", "On Loving God"),
        B("Humility is the mother of salvation.", "St. Bernard of Clairvaux"),
        B("Actions speak louder than words; let your words teach and your actions speak.", "St. Anthony of Padua"),
        B("If you are what you should be, you will set the whole world ablaze!", "St. Catherine of Siena", "cf. Letter 368"),
        B("All for the greater glory of God.", "St. Ignatius of Loyola", "Motto of the Society of Jesus"),
        B("Take, Lord, and receive all my liberty, my memory, my understanding, and my entire will.", "St. Ignatius of Loyola", "Spiritual Exercises 234"),
        B("Love ought to show itself in deeds more than in words.", "St. Ignatius of Loyola", "Spiritual Exercises 230"),
        B("Let nothing disturb you, let nothing frighten you. All things pass. God does not change.", "St. Teresa of Ávila", "Nada te turbe"),
        B("God alone suffices.", "St. Teresa of Ávila", "Nada te turbe"),
        B("In the evening of life, we will be judged on love alone.", "St. John of the Cross", "Sayings of Light and Love"),
        B("Where there is no love, put love — and you will find love.", "St. John of the Cross", "Letter of 6 July 1591"),
        B("Apart from the cross, there is no other ladder by which we may get to heaven.", "St. Rose of Lima"),
        B("Go to the poor: you will find God.", "St. Vincent de Paul"),
        B("Never will anyone who says his Rosary every day be led astray.", "St. Louis de Montfort", "The Secret of the Rosary"),
        B("My vocation is love.", "St. Thérèse of Lisieux", "Story of a Soul"),
        B("I shall spend my heaven doing good on earth.", "St. Thérèse of Lisieux"),
        B("Holy Communion is the shortest and safest way to Heaven.", "St. Pius X"),
        B("Jesus, I trust in You.", "St. Faustina Kowalska", "Diary 47"),
        B("A humble soul does not trust itself, but places all its confidence in God.", "St. Faustina Kowalska"),
        B("Pray, hope, and don't worry. Worry is useless. God is merciful and will hear your prayer.", "St. Padre Pio"),
        B("The rosary is the weapon for these times.", "St. Padre Pio"),
        B("Not all of us can do great things. But we can do small things with great love.", "St. Teresa of Calcutta"),
        B("Be faithful in small things because it is in them that your strength lies.", "St. Teresa of Calcutta"),
        B("God does not require that we be successful, only that we be faithful.", "St. Teresa of Calcutta"),
        B("We are an Easter people and Alleluia is our song!", "Pope St. John Paul II"),
        B("Faith and reason are like two wings on which the human spirit rises to the contemplation of truth.", "Pope St. John Paul II", "Fides et Ratio"),
        B("Do not be afraid. Do not be satisfied with mediocrity.", "Pope St. John Paul II"),
    };
}
