// Services/QuoteSetManager.cs
// Central coordinator: loads local + GitHub quote sets and serves random quotes.
using QuoteScreensaver.Models;

namespace QuoteScreensaver.Services;

/// <summary>
/// Manages all loaded <see cref="QuoteSet"/>s and provides random quote selection.
/// Initialization is asynchronous (GitHub loading), but built-in defaults are
/// available immediately so the screensaver never starts blank.
/// </summary>
public sealed class QuoteSetManager
{
    private readonly AppSettings _settings;
    private readonly SettingsManager _settingsManager;
    private readonly LocalQuoteLoader _localLoader = new();
    private readonly GitHubQuoteLoader _githubLoader;

    private readonly List<QuoteSet> _sets = new();
    private readonly List<Quote> _allQuotes = new();
    private readonly Dictionary<Quote, int> _quoteIndexMap = new();
    private readonly List<int> _shuffledIndices = new();
    private int _shufflePos = 0;
    private readonly List<int[]> _history = new();   // groups of shown quote-indices
    private int _historyPos = -1;

    // Thread-safety for background GitHub refresh
    private readonly object _lock = new();

    public QuoteSetManager(AppSettings settings, SettingsManager settingsManager)
    {
        _settings = settings;
        _settingsManager = settingsManager;
        _githubLoader = new GitHubQuoteLoader(settingsManager.CacheDirectory);
    }

    /// <summary>
    /// Returns all currently loaded <see cref="QuoteSet"/>s (thread-safe snapshot).
    /// </summary>
    public IReadOnlyList<QuoteSet> Sets
    {
        get { lock (_lock) { return _sets.ToArray(); } }
    }

    /// <summary>Total number of quotes across all enabled sets.</summary>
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
        // Always load built-in defaults first so there's something to show
        LoadBuiltInDefaults();

        if (_settings.SourceMode != QuoteSourceMode.GitHub)
            LoadLocalQuotes();

        // Fire-and-forget GitHub loading — fall back to bundled default URL
        if (_settings.SourceMode != QuoteSourceMode.Local)
        {
            var url = string.IsNullOrWhiteSpace(_settings.GitHubUrl)
                      ? AppSettings.DefaultGitHubUrl
                      : _settings.GitHubUrl;
            _ = LoadGitHubAsync(url);
        }
    }

    /// <summary>Forces a full reload of all sources (used by 'R' keyboard shortcut).</summary>
    public async Task ReloadAsync()
    {
        lock (_lock)
        {
            _sets.Clear();
            _allQuotes.Clear();
            _quoteIndexMap.Clear();
        }

        LoadBuiltInDefaults();

        if (_settings.SourceMode != QuoteSourceMode.GitHub)
            LoadLocalQuotes();

        if (_settings.SourceMode != QuoteSourceMode.Local)
        {
            var url = string.IsNullOrWhiteSpace(_settings.GitHubUrl)
                      ? AppSettings.DefaultGitHubUrl
                      : _settings.GitHubUrl;
            await LoadGitHubAsync(url, forceRefresh: true);
        }
    }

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

            count = Math.Min(count, _allQuotes.Count);
            var group = PickDistinct(count);

            // Push to history, trim old entries
            if (_historyPos < _history.Count - 1)
                _history.RemoveRange(_historyPos + 1, _history.Count - _historyPos - 1);
            _history.Add(group.Select(q => _quoteIndexMap.GetValueOrDefault(q, -1)).ToArray());
            if (_history.Count > 50) _history.RemoveAt(0);
            _historyPos = _history.Count - 1;

            return group.ToArray();
        }
    }

    /// <summary>Returns the previous group from history, or null if history is empty.</summary>
    public Quote[]? PreviousGroup()
    {
        lock (_lock)
        {
            if (_historyPos < 0 || _history.Count == 0) return null;
            if (_historyPos > 0) _historyPos--;  // clamp at 0 — re-shows first group rather than falling through to NextGroup
            return _history[_historyPos]
                   .Where(i => i >= 0 && i < _allQuotes.Count)
                   .Select(i => _allQuotes[i])
                   .ToArray();
        }
    }

    // ── Private loading ───────────────────────────────────────────────────────

    private void LoadBuiltInDefaults()
    {
        var defaults = new QuoteSet
        {
            Name       = "Catholic Saints (built-in)",
            SourcePath = "(built-in)",
            Origin     = QuoteSetOrigin.BuiltIn,
            Quotes     = BuiltInQuotes,
            LoadedAt   = DateTime.UtcNow
        };
        MergeSet(defaults);
    }

    private void LoadLocalQuotes()
    {
        var folder = string.IsNullOrWhiteSpace(_settings.LocalQuotesFolder)
                   ? AppContext.BaseDirectory
                   : _settings.LocalQuotesFolder;

        var sets = _localLoader.LoadFromFolder(folder);
        foreach (var s in sets) MergeSet(s);
    }

    private async Task LoadGitHubAsync(string url, bool forceRefresh = false)
    {
        try
        {
            var sets = await _githubLoader.LoadAsync(url, _settings.CacheRefresh, forceRefresh);
            foreach (var s in sets) MergeSet(s);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[QuoteSetManager] GitHub load error: {ex.Message}");
        }
    }

    private void MergeSet(QuoteSet set)
    {
        if (set.IsEmpty) return;
        lock (_lock)
        {
            // Replace existing set with same name if reloading
            var existing = _sets.FindIndex(s => s.Name == set.Name && s.Origin == set.Origin);
            if (existing >= 0) _sets[existing] = set;
            else                _sets.Add(set);

            RebuildQuoteList();
        }
    }

    private void RebuildQuoteList()
    {
        // Must be called while holding _lock
        _allQuotes.Clear();
        _quoteIndexMap.Clear();

        var enabledSets = _settings.EnabledSets.Split(',', StringSplitOptions.RemoveEmptyEntries)
                                                .Select(s => s.Trim())
                                                .ToHashSet(StringComparer.OrdinalIgnoreCase);

        foreach (var set in _sets)
        {
            // If EnabledSets is empty, all sets are enabled
            if (enabledSets.Count > 0 && !enabledSets.Contains(set.Name)) continue;
            _allQuotes.AddRange(set.Quotes);
        }

        for (int i = 0; i < _allQuotes.Count; i++)
            _quoteIndexMap[_allQuotes[i]] = i;

        Reshuffle();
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

        for (int attempt = 0; attempt < _allQuotes.Count && result.Count < count; attempt++)
        {
            if (_shufflePos >= _shuffledIndices.Count) Reshuffle();
            int idx = _shuffledIndices[_shufflePos++];
            if (usedIndices.Add(idx)) result.Add(_allQuotes[idx]);
        }

        return result;
    }

    // ── Built-in default quotes (Catholic Saints — offline fallback) ──────────
    // Always available with no network. Expanded set loads from DefaultGitHubUrl.

    private static readonly IReadOnlyList<Quote> BuiltInQuotes = new[]
    {
        new Quote { Text = "Pray, hope, and don't worry. Worry is useless. God is merciful and will hear your prayer.", Author = "St. Padre Pio" },
        new Quote { Text = "Not all of us can do great things. But we can do small things with great love.", Author = "St. Teresa of Calcutta" },
        new Quote { Text = "You have made us for Yourself, O Lord, and our heart is restless until it rests in You.", Author = "St. Augustine" },
        new Quote { Text = "Faith is to believe what you do not see. The reward of faith is to see what you believe.", Author = "St. Augustine" },
        new Quote { Text = "Preach the Gospel at all times, and when necessary, use words.", Author = "St. Francis of Assisi" },
        new Quote { Text = "Lord, make me an instrument of Your peace.", Author = "St. Francis of Assisi" },
        new Quote { Text = "To one who has faith, no explanation is necessary. To one without faith, no explanation is possible.", Author = "St. Thomas Aquinas" },
        new Quote { Text = "If you are what you should be, you will set the whole world ablaze!", Author = "St. Catherine of Siena" },
        new Quote { Text = "Be who God meant you to be and you will set the world on fire.", Author = "St. Catherine of Siena" },
        new Quote { Text = "My vocation is love.", Author = "St. Thérèse of Lisieux" },
        new Quote { Text = "I shall spend my heaven doing good on earth.", Author = "St. Thérèse of Lisieux" },
        new Quote { Text = "Let nothing disturb you, let nothing frighten you. All things pass. God does not change.", Author = "St. Teresa of Ávila" },
        new Quote { Text = "God alone suffices.", Author = "St. Teresa of Ávila" },
        new Quote { Text = "In the evening of life, we will be judged on love alone.", Author = "St. John of the Cross" },
        new Quote { Text = "Where there is no love, put love — and you will find love.", Author = "St. John of the Cross" },
        new Quote { Text = "Jesus, I trust in You.", Author = "St. Faustina Kowalska" },
        new Quote { Text = "A humble soul does not trust itself, but places all its confidence in God.", Author = "St. Faustina Kowalska" },
        new Quote { Text = "We are an Easter people and Alleluia is our song!", Author = "Pope St. John Paul II" },
        new Quote { Text = "Faith and reason are like two wings on which the human spirit rises to the contemplation of truth.", Author = "Pope St. John Paul II" },
        new Quote { Text = "Do not be afraid. Do not be satisfied with mediocrity.", Author = "Pope St. John Paul II" },
        new Quote { Text = "All for the greater glory of God.", Author = "St. Ignatius of Loyola" },
        new Quote { Text = "Go forth and set the world on fire.", Author = "St. Ignatius of Loyola" },
        new Quote { Text = "Act as if everything depended on you; trust as if everything depended on God.", Author = "St. Ignatius of Loyola" },
        new Quote { Text = "I am not afraid… I was born to do this.", Author = "St. Joan of Arc" },
        new Quote { Text = "The measure of love is to love without measure.", Author = "St. Francis de Sales" },
        new Quote { Text = "Start by doing what is necessary, then what is possible, and suddenly you are doing the impossible.", Author = "St. Francis of Assisi" },
        new Quote { Text = "The rosary is the weapon for these times.", Author = "St. Padre Pio" },
        new Quote { Text = "Be faithful in small things because it is in them that your strength lies.", Author = "St. Teresa of Calcutta" },
        new Quote { Text = "God does not require that we be successful, only that we be faithful.", Author = "St. Teresa of Calcutta" },
        new Quote { Text = "Go to the poor: you will find God.", Author = "St. Vincent de Paul" },
        new Quote { Text = "Humility is the mother of salvation.", Author = "St. Bernard of Clairvaux" },
        new Quote { Text = "Never will anyone who says his Rosary every day be led astray.", Author = "St. Louis de Montfort" },
        new Quote { Text = "Holy Communion is the shortest and safest way to Heaven.", Author = "St. Pius X" },
        new Quote { Text = "Apart from the cross, there is no other ladder by which we may get to heaven.", Author = "St. Rose of Lima" },
        new Quote { Text = "Actions speak louder than words; let your words teach and your actions speak.", Author = "St. Anthony of Padua" },
    };
}
