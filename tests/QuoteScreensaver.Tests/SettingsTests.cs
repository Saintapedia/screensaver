using System.Drawing;
using QuoteScreensaver.Models;
using QuoteScreensaver.Services;

namespace QuoteScreensaver.Tests;

public class AppSettingsTests
{
    [Fact]
    public void Defaults_survive_normalize_unchanged()
    {
        var s = new AppSettings();
        s.Normalize();

        Assert.Equal(12f, s.DisplayDurationSeconds);
        Assert.Equal(1.5f, s.FadeDurationSeconds);
        Assert.Equal(1, s.MaxQuotesOnScreen);
        Assert.Equal(30, s.TargetFps);
        Assert.Equal("Segoe UI", s.FontFamily);
        Assert.Empty(s.EnabledSetIds);
    }

    [Fact]
    public void Out_of_range_values_are_clamped()
    {
        var s = new AppSettings
        {
            DisplayDurationSeconds = -5,
            FadeDurationSeconds    = 0,
            SpeedMultiplier        = 99,
            MaxQuotesOnScreen      = 40,
            TargetFps              = 1000,
            FontFamily             = "  ",
            SourceMode             = (QuoteSourceMode)17,
            CacheRefresh           = (CacheRefreshInterval)(-1),
            LocalQuotesFolder      = null!,
            GitHubUrl              = null!,
            EnabledSetIds          = null!,
        };
        s.Normalize();

        Assert.Equal(AppSettings.MinDisplaySeconds, s.DisplayDurationSeconds);
        Assert.Equal(AppSettings.MinFadeSeconds, s.FadeDurationSeconds);
        Assert.Equal(AppSettings.MaxSpeed, s.SpeedMultiplier);
        Assert.Equal(3, s.MaxQuotesOnScreen);
        Assert.Equal(60, s.TargetFps);
        Assert.Equal("Segoe UI", s.FontFamily);
        Assert.Equal(QuoteSourceMode.Both, s.SourceMode);
        Assert.Equal(CacheRefreshInterval.Daily, s.CacheRefresh);
        Assert.Equal("", s.LocalQuotesFolder);
        Assert.Equal("", s.GitHubUrl);
        Assert.NotNull(s.EnabledSetIds);
    }

    [Fact]
    public void Not_a_number_falls_back_to_default()
    {
        var s = new AppSettings { FadeDurationSeconds = float.NaN, SpeedMultiplier = float.PositiveInfinity };
        s.Normalize();
        Assert.Equal(AppSettings.DefaultFadeSeconds, s.FadeDurationSeconds);
        Assert.Equal(AppSettings.DefaultSpeed, s.SpeedMultiplier);
    }

    [Fact]
    public void Colours_become_opaque_and_text_never_matches_background()
    {
        var s = new AppSettings { BackgroundColorArgb = 0x00102030, TextColorArgb = 0x00102030 };
        s.Normalize();

        Assert.Equal(255, s.BackgroundColor.A);
        Assert.Equal(255, s.TextColor.A);
        Assert.NotEqual(s.BackgroundColorArgb, s.TextColorArgb);

        var light = new AppSettings { BackgroundColor = Color.White, TextColor = Color.White };
        light.Normalize();
        Assert.True(light.TextColor.GetBrightness() < 0.5f);
    }

    [Fact]
    public void Legacy_name_list_is_migrated_and_matches_any_origin()
    {
        var s = new AppSettings { EnabledSets = "scripture, my quotes ,scripture" };
        s.Normalize();

        Assert.Null(s.EnabledSets);
        Assert.Equal(new[] { "*:scripture", "*:my quotes" }, s.EnabledSetIds);
        Assert.True(s.IsSetEnabled(new QuoteSet { Name = "Scripture", Origin = QuoteSetOrigin.GitHub }));
        Assert.True(s.IsSetEnabled(new QuoteSet { Name = "my quotes", Origin = QuoteSetOrigin.Local }));
        Assert.False(s.IsSetEnabled(new QuoteSet { Name = "other", Origin = QuoteSetOrigin.Local }));
    }

    [Fact]
    public void Set_ids_distinguish_origin_and_allow_commas_in_names()
    {
        var local  = new QuoteSet { Name = "Faith, Hope", Origin = QuoteSetOrigin.Local };
        var github = new QuoteSet { Name = "Faith, Hope", Origin = QuoteSetOrigin.GitHub };

        var s = new AppSettings { EnabledSetIds = { local.Id } };
        s.Normalize();

        Assert.True(s.IsSetEnabled(local));
        Assert.False(s.IsSetEnabled(github));
        Assert.True(new AppSettings().IsSetEnabled(github)); // empty list = everything
    }
}

public class SettingsManagerTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "qs-tests-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        try { Directory.Delete(_dir, recursive: true); } catch { }
    }

    [Fact]
    public void Missing_file_gives_defaults_with_the_user_quotes_folder()
    {
        var manager = new SettingsManager(_dir);
        var s = manager.Load();

        Assert.Equal(manager.QuotesDirectory, s.LocalQuotesFolder);
        Assert.Equal(QuoteSourceMode.Both, s.SourceMode);
    }

    [Fact]
    public void Save_then_load_round_trips()
    {
        var manager = new SettingsManager(_dir);
        var s = manager.Load();
        s.DisplayDurationSeconds = 30;
        s.EnabledSetIds = new List<string> { "GitHub:scripture" };
        s.TextColor = Color.FromArgb(1, 2, 3);
        manager.Save(s);

        var loaded = manager.Load();
        Assert.Equal(30f, loaded.DisplayDurationSeconds);
        Assert.Equal(new[] { "GitHub:scripture" }, loaded.EnabledSetIds);
        Assert.Equal(Color.FromArgb(1, 2, 3).ToArgb(), loaded.TextColorArgb);
        Assert.DoesNotContain("\"EnabledSets\"", File.ReadAllText(manager.SettingsFilePath));
    }

    [Fact]
    public void Hand_edited_file_is_validated_on_load()
    {
        Directory.CreateDirectory(_dir);
        var manager = new SettingsManager(_dir);
        File.WriteAllText(manager.SettingsFilePath,
            """
            {
              // comments and trailing commas are tolerated
              "DisplayDurationSeconds": 99999,
              "FadeDurationSeconds": 0,
              "MaxQuotesOnScreen": 0,
              "EnabledSets": "scripture,church_fathers",
            }
            """);

        var s = manager.Load();
        Assert.Equal(AppSettings.MaxDisplaySeconds, s.DisplayDurationSeconds);
        Assert.Equal(AppSettings.MinFadeSeconds, s.FadeDurationSeconds);
        Assert.Equal(1, s.MaxQuotesOnScreen);
        Assert.Equal(new[] { "*:scripture", "*:church_fathers" }, s.EnabledSetIds);
    }

    [Fact]
    public void Corrupt_file_is_set_aside_and_defaults_are_used()
    {
        Directory.CreateDirectory(_dir);
        var manager = new SettingsManager(_dir);
        File.WriteAllText(manager.SettingsFilePath, "{ this is not json");

        var s = manager.Load();

        Assert.Equal(AppSettings.DefaultDisplaySeconds, s.DisplayDurationSeconds);
        Assert.False(File.Exists(manager.SettingsFilePath));
        Assert.True(File.Exists(Path.Combine(_dir, "settings.bad.json")));
    }
}

public class LogTests
{
    [Fact]
    public void Writes_lines_once_initialized()
    {
        var dir = Path.Combine(Path.GetTempPath(), "qs-log-" + Guid.NewGuid().ToString("N"));
        try
        {
            Log.Initialize(dir);
            Log.Error("Test", "something failed", new InvalidOperationException("boom"));

            var text = File.ReadAllText(Path.Combine(dir, "log.txt"));
            Assert.Contains("ERROR [Test] something failed: InvalidOperationException: boom", text);
        }
        finally
        {
            try { Directory.Delete(dir, recursive: true); } catch { }
        }
    }
}
