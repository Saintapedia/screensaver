using QuoteScreensaver.Models;
using QuoteScreensaver.Services;

namespace QuoteScreensaver.Tests;

public class QuoteSetManagerTests : IDisposable
{
    private const string PackUrl = "https://raw.githubusercontent.com/user/repo/main/pack.csv";

    private readonly string _dir = Path.Combine(Path.GetTempPath(), "qs-mgr-" + Guid.NewGuid().ToString("N"));
    private readonly SettingsManager _settingsManager;
    private readonly FakeHandler _http = new();

    public QuoteSetManagerTests()
    {
        _settingsManager = new SettingsManager(_dir);
        _settingsManager.EnsureDirectoriesExist();
    }

    public void Dispose()
    {
        try { Directory.Delete(_dir, recursive: true); } catch { }
    }

    private AppSettings LocalOnlySettings()
    {
        var s = _settingsManager.Load();
        s.SourceMode = QuoteSourceMode.Local;
        return s;
    }

    private QuoteSetManager NewManager(AppSettings settings) =>
        new(settings, _settingsManager, new GitHubQuoteLoader(_settingsManager.CacheDirectory, _http));

    private void WriteLocal(string fileName, string content) =>
        File.WriteAllText(Path.Combine(_settingsManager.QuotesDirectory, fileName), content);

    private static string NumberedQuotes(int count, string prefix = "Quote number") =>
        string.Join("\n", Enumerable.Range(1, count).Select(i => $"{prefix} {i} -- Author {i}"));

    // ── Built-in fallback ─────────────────────────────────────────────────────

    [Fact]
    public void Built_in_quotes_are_shown_when_nothing_else_is_available()
    {
        var manager = NewManager(LocalOnlySettings());
        manager.InitializeSync();

        Assert.Equal(QuoteSetManager.BuiltInQuotes.Count, manager.TotalQuotes);
        Assert.NotEmpty(manager.NextGroup(1));
    }

    [Fact]
    public void Built_in_quotes_step_aside_once_another_set_has_quotes()
    {
        WriteLocal("mine.txt", NumberedQuotes(5));
        var manager = NewManager(LocalOnlySettings());
        manager.InitializeSync();

        Assert.Equal(5, manager.TotalQuotes);
        Assert.Equal(2, manager.Sets.Count); // still listed, just not in rotation

        var shown = Enumerable.Range(0, 20).SelectMany(_ => manager.NextGroup(1)).ToList();
        Assert.All(shown, q => Assert.Equal("mine", q.SourceName));
    }

    [Fact]
    public async Task Built_ins_are_replaced_when_the_github_pack_arrives()
    {
        var settings = _settingsManager.Load();
        settings.SourceMode = QuoteSourceMode.GitHub;
        settings.GitHubUrl  = PackUrl;
        _http.Respond(PackUrl, "Quote,Author\nFrom GitHub one,A\nFrom GitHub two,B\n");

        var manager = NewManager(settings);
        int changes = 0;
        manager.SetsChanged += (_, _) => changes++;

        await manager.InitializeAsync();

        Assert.Equal(2, manager.TotalQuotes);
        Assert.Equal(2, changes); // built-in, then GitHub
    }

    [Fact]
    public async Task Github_failure_leaves_the_built_ins_in_place()
    {
        var settings = _settingsManager.Load();
        settings.SourceMode = QuoteSourceMode.GitHub;
        settings.GitHubUrl  = PackUrl;
        _http.GoOffline();

        var manager = NewManager(settings);
        await manager.InitializeAsync();

        Assert.Equal(QuoteSetManager.BuiltInQuotes.Count, manager.TotalQuotes);
    }

    // ── Duplicates ────────────────────────────────────────────────────────────

    [Fact]
    public void A_quote_in_two_sets_is_shown_once()
    {
        WriteLocal("a.txt", "Pray, hope, and don't worry. -- St. Padre Pio\nOnly in A -- X");
        WriteLocal("b.csv", "Quote,Author\n\"Pray, hope and don’t worry\",Padre Pio\nOnly in B,Y\n");

        var manager = NewManager(LocalOnlySettings());
        manager.InitializeSync();

        Assert.Equal(3, manager.TotalQuotes);
    }

    [Fact]
    public void Dedup_key_ignores_case_punctuation_and_spacing()
    {
        Assert.Equal(QuoteSetManager.DedupKey("Pray, hope, and don't worry."),
                     QuoteSetManager.DedupKey("pray hope and dont   worry"));
        Assert.NotEqual(QuoteSetManager.DedupKey("God alone suffices."),
                        QuoteSetManager.DedupKey("God alone suffices not."));
    }

    // ── Enabled sets ──────────────────────────────────────────────────────────

    [Fact]
    public void Only_enabled_sets_contribute_and_ids_tell_same_named_sets_apart()
    {
        WriteLocal("one.txt", NumberedQuotes(3, "One"));
        WriteLocal("two.txt", NumberedQuotes(4, "Two"));

        var settings = LocalOnlySettings();
        settings.EnabledSetIds = new List<string> { QuoteSet.MakeId(QuoteSetOrigin.Local, "two") };
        var manager = NewManager(settings);
        manager.InitializeSync();
        Assert.Equal(4, manager.TotalQuotes);

        // A GitHub set that happens to share the name is a different set.
        settings.EnabledSetIds = new List<string> { QuoteSet.MakeId(QuoteSetOrigin.GitHub, "two") };
        manager.RefreshEnabledSets();
        Assert.Equal(QuoteSetManager.BuiltInQuotes.Count, manager.TotalQuotes); // nothing enabled → fallback

        settings.EnabledSetIds = new List<string>();
        manager.RefreshEnabledSets();
        Assert.Equal(7, manager.TotalQuotes);
    }

    // ── Selection and history ─────────────────────────────────────────────────

    [Fact]
    public void Every_quote_is_shown_once_before_any_repeats()
    {
        WriteLocal("mine.txt", NumberedQuotes(12));
        var manager = NewManager(LocalOnlySettings());
        manager.InitializeSync();

        var firstPass = Enumerable.Range(0, 12).Select(_ => manager.NextGroup(1).Single().Text).ToList();
        Assert.Equal(12, firstPass.Distinct().Count());
    }

    [Fact]
    public void A_group_never_contains_the_same_quote_twice()
    {
        WriteLocal("mine.txt", NumberedQuotes(4));
        var manager = NewManager(LocalOnlySettings());
        manager.InitializeSync();

        for (int i = 0; i < 30; i++)
        {
            var group = manager.NextGroup(3);
            Assert.Equal(3, group.Length);
            Assert.Equal(3, group.Distinct().Count());
        }
        Assert.Equal(4, manager.NextGroup(9).Length); // capped at what exists
    }

    [Fact]
    public void Previous_returns_what_was_actually_shown_and_next_replays_forward()
    {
        WriteLocal("mine.txt", NumberedQuotes(10));
        var manager = NewManager(LocalOnlySettings());
        manager.InitializeSync();

        Assert.Null(manager.PreviousGroup());

        var first  = manager.NextGroup(1).Single();
        var second = manager.NextGroup(1).Single();
        var third  = manager.NextGroup(1).Single();

        Assert.Same(second, manager.PreviousGroup()!.Single());
        Assert.Same(first,  manager.PreviousGroup()!.Single());
        Assert.Same(first,  manager.PreviousGroup()!.Single()); // stays at the start
        Assert.Same(second, manager.NextGroup(1).Single());
        Assert.Same(third,  manager.NextGroup(1).Single());
    }

    [Fact]
    public async Task Previous_still_shows_the_right_quote_after_the_pool_is_rebuilt()
    {
        // Start with a local file, then let a GitHub pack arrive, which rebuilds
        // and reshuffles the pool. History must not point at different quotes.
        WriteLocal("mine.txt", NumberedQuotes(6));
        var settings = _settingsManager.Load();
        settings.SourceMode = QuoteSourceMode.Local;
        var manager = NewManager(settings);
        manager.InitializeSync();

        var first  = manager.NextGroup(1).Single();
        var second = manager.NextGroup(1).Single();

        settings.SourceMode = QuoteSourceMode.Both;
        settings.GitHubUrl  = PackUrl;
        _http.Respond(PackUrl, "Quote,Author\n" + string.Join("\n", Enumerable.Range(1, 40).Select(i => $"Remote {i},R{i}")));
        await manager.ReloadAsync();
        Assert.Equal(46, manager.TotalQuotes);

        manager.NextGroup(1);
        Assert.Equal(second.Text, manager.PreviousGroup()!.Single().Text);
        Assert.Equal(first.Text,  manager.PreviousGroup()!.Single().Text);
    }
}
