// Models/AppSettings.cs
// All configurable settings for the screensaver, with serialization-friendly defaults.
using System.Drawing;
using System.Text.Json.Serialization;

namespace QuoteScreensaver.Models;

/// <summary>Quote source mode — which sources to load quotes from.</summary>
public enum QuoteSourceMode { Local, GitHub, Both }

/// <summary>How often the GitHub cache should be refreshed.</summary>
public enum CacheRefreshInterval { Manual, Daily, Weekly, Monthly }

/// <summary>
/// All user-configurable settings. Serialised to/from JSON via SettingsManager.
/// All properties have sensible defaults so the app works out-of-the-box.
/// Call <see cref="Normalize"/> after loading from disk — it clamps every value
/// into its supported range so a hand-edited or damaged file cannot misbehave.
/// </summary>
public sealed class AppSettings
{
    // ── Supported ranges (shared with the settings dialog) ────────────────────
    public const float MinDisplaySeconds = 1f,   MaxDisplaySeconds = 120f, DefaultDisplaySeconds = 12f;
    public const float MinFadeSeconds    = 0.1f, MaxFadeSeconds    = 5f,   DefaultFadeSeconds    = 1.5f;
    public const float MinSpeed          = 0.1f, MaxSpeed          = 3f,   DefaultSpeed          = 1f;
    public const int   MinQuotes         = 1,    MaxQuotes         = 3;
    public const int   MinFps            = 15,   MaxFps            = 60,   DefaultFps            = 30;
    public const string DefaultFontFamily = "Segoe UI";

    private static readonly Color DefaultBackground = Color.FromArgb(255, 10, 10, 20);
    private static readonly Color DefaultText       = Color.FromArgb(255, 230, 220, 200);

    // ── Quote Sources ──────────────────────────────────────────────────────────
    public QuoteSourceMode SourceMode { get; set; } = QuoteSourceMode.Both;

    /// <summary>Folder to scan for local .txt / .csv files.</summary>
    public string LocalQuotesFolder { get; set; } = string.Empty;

    /// <summary>GitHub URL (raw file, folder API, or repo tree URL).</summary>
    public string GitHubUrl { get; set; } = string.Empty;

    /// <summary>
    /// IDs (<see cref="QuoteSet.Id"/>) of the enabled quote sets. Empty = all enabled.
    /// </summary>
    public List<string> EnabledSetIds { get; set; } = new();

    /// <summary>
    /// Legacy (≤ 1.0.3) comma-separated list of enabled set names. Read once and
    /// migrated into <see cref="EnabledSetIds"/> by <see cref="Normalize"/>; never written.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? EnabledSets { get; set; }

    public CacheRefreshInterval CacheRefresh { get; set; } = CacheRefreshInterval.Daily;

    // ── Display ───────────────────────────────────────────────────────────────
    /// <summary>Seconds each quote group is visible before fading out.</summary>
    public float DisplayDurationSeconds { get; set; } = DefaultDisplaySeconds;

    /// <summary>Seconds for a full fade-in or fade-out transition.</summary>
    public float FadeDurationSeconds { get; set; } = DefaultFadeSeconds;

    /// <summary>Maximum number of quotes visible on screen at once (1–3).</summary>
    public int MaxQuotesOnScreen { get; set; } = 1;

    /// <summary>Movement speed multiplier (1 = default).</summary>
    public float SpeedMultiplier { get; set; } = DefaultSpeed;

    /// <summary>Animation frame rate (15–60). Not in the dialog; edit settings.json.</summary>
    public int TargetFps { get; set; } = DefaultFps;

    public bool ShowAuthor { get; set; } = true;
    public bool EnableCollisions { get; set; } = true;
    public bool ShowTextShadow { get; set; } = true;

    /// <summary>
    /// Show subtle Saintapedia branding (drifting watermark) while the screensaver runs.
    /// On by default; users can turn it off in Settings → Appearance.
    /// </summary>
    public bool ShowBranding { get; set; } = true;

    // ── Appearance ────────────────────────────────────────────────────────────
    /// <summary>Background color stored as ARGB int for JSON serialization.</summary>
    public int BackgroundColorArgb { get; set; } = DefaultBackground.ToArgb();

    /// <summary>Text color stored as ARGB int.</summary>
    public int TextColorArgb { get; set; } = DefaultText.ToArgb();

    /// <summary>Font family for quotes.</summary>
    public string FontFamily { get; set; } = DefaultFontFamily;

    // ── Computed colour properties (not serialized) ───────────────────────────
    [JsonIgnore]
    public Color BackgroundColor
    {
        get => Color.FromArgb(BackgroundColorArgb);
        set => BackgroundColorArgb = value.ToArgb();
    }

    [JsonIgnore]
    public Color TextColor
    {
        get => Color.FromArgb(TextColorArgb);
        set => TextColorArgb = value.ToArgb();
    }

    // ── Enabled-set helpers ───────────────────────────────────────────────────

    /// <summary>Prefix marking an entry migrated from the legacy name list (any origin).</summary>
    public const string AnyOriginPrefix = "*:";

    /// <summary>True if <paramref name="set"/> should contribute quotes.</summary>
    public bool IsSetEnabled(QuoteSet set)
    {
        if (EnabledSetIds.Count == 0) return true; // empty = everything
        foreach (var id in EnabledSetIds)
        {
            if (string.Equals(id, set.Id, StringComparison.OrdinalIgnoreCase)) return true;
            if (id.StartsWith(AnyOriginPrefix, StringComparison.Ordinal) &&
                string.Equals(id[AnyOriginPrefix.Length..], set.Name, StringComparison.OrdinalIgnoreCase))
                return true;
        }
        return false;
    }

    // ── Validation ────────────────────────────────────────────────────────────

    /// <summary>
    /// Clamps every value into its supported range, replaces missing values with
    /// defaults, and migrates legacy fields. Safe to call repeatedly.
    /// </summary>
    public void Normalize()
    {
        if (!Enum.IsDefined(SourceMode))   SourceMode   = QuoteSourceMode.Both;
        if (!Enum.IsDefined(CacheRefresh)) CacheRefresh = CacheRefreshInterval.Daily;

        LocalQuotesFolder = (LocalQuotesFolder ?? string.Empty).Trim();
        GitHubUrl         = (GitHubUrl ?? string.Empty).Trim();

        DisplayDurationSeconds = ClampOrDefault(DisplayDurationSeconds, MinDisplaySeconds, MaxDisplaySeconds, DefaultDisplaySeconds);
        FadeDurationSeconds    = ClampOrDefault(FadeDurationSeconds,    MinFadeSeconds,    MaxFadeSeconds,    DefaultFadeSeconds);
        SpeedMultiplier        = ClampOrDefault(SpeedMultiplier,        MinSpeed,          MaxSpeed,          DefaultSpeed);
        MaxQuotesOnScreen      = Math.Clamp(MaxQuotesOnScreen, MinQuotes, MaxQuotes);
        TargetFps              = TargetFps <= 0 ? DefaultFps : Math.Clamp(TargetFps, MinFps, MaxFps);

        FontFamily = string.IsNullOrWhiteSpace(FontFamily) ? DefaultFontFamily : FontFamily.Trim();

        // Colours are always opaque; the fade is applied separately.
        BackgroundColorArgb |= unchecked((int)0xFF000000);
        TextColorArgb       |= unchecked((int)0xFF000000);
        if (TextColorArgb == BackgroundColorArgb)
        {
            // Text would be invisible — pick a readable colour for this background.
            var bg = BackgroundColor;
            bool darkBackground = (bg.R * 299 + bg.G * 587 + bg.B * 114) / 1000 < 128;
            TextColor = darkBackground ? DefaultText : DefaultBackground;
        }

        // ── Enabled sets: clean up, then migrate the legacy name list ─────────
        EnabledSetIds = (EnabledSetIds ?? new List<string>())
            .Where(id => !string.IsNullOrWhiteSpace(id))
            .Select(id => id.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (EnabledSets is not null)
        {
            if (EnabledSetIds.Count == 0)
            {
                EnabledSetIds = EnabledSets
                    .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .Select(name => AnyOriginPrefix + name)
                    .ToList();
            }
            EnabledSets = null;
        }
    }

    private static float ClampOrDefault(float value, float min, float max, float fallback) =>
        float.IsFinite(value) ? Math.Clamp(value, min, max) : fallback;

    // ── Default GitHub source ─────────────────────────────────────────────────
    /// <summary>
    /// The default GitHub quote source used when no URL is configured.
    /// Points to the Catholic Saints CSV in this repository.
    /// </summary>
    [JsonIgnore]
    public const string DefaultGitHubUrl =
        "https://raw.githubusercontent.com/Saintapedia/screensaver/main/quotes/catholic_saints.csv";

    // ── Preset GitHub URLs ────────────────────────────────────────────────────
    /// <summary>Built-in example GitHub raw-file URLs for popular quote sources.</summary>
    [JsonIgnore]
    public static readonly IReadOnlyList<(string Label, string Url)> GitHubPresets = new[]
    {
        // ── Saintapedia packs (this repo) ─────────────────────────────────────
        ("✝  Catholic Saints (default)",
            "https://raw.githubusercontent.com/Saintapedia/screensaver/main/quotes/catholic_saints.csv"),
        ("🏛  Classical Western Civilization",
            "https://raw.githubusercontent.com/Saintapedia/screensaver/main/quotes/western_civilization.csv"),
        ("✝  Church Fathers (Patristics)",
            "https://raw.githubusercontent.com/Saintapedia/screensaver/main/quotes/church_fathers.csv"),
        ("📖  Sacred Scripture",
            "https://raw.githubusercontent.com/Saintapedia/screensaver/main/quotes/scripture.csv"),
        ("⚖  Virtues & Wisdom",
            "https://raw.githubusercontent.com/Saintapedia/screensaver/main/quotes/virtues_and_wisdom.csv"),
        ("✝  Faith & Inspiration (Scripture + saints)",
            "https://raw.githubusercontent.com/Saintapedia/screensaver/main/quotes/faith_inspiration.csv"),
        // Load every pack in the quotes/ folder at once
        ("📚  All Saintapedia packs (folder)",
            "https://github.com/Saintapedia/screensaver/tree/main/quotes"),
        // ── Public third-party ────────────────────────────────────────────────
        ("Stoic quotes (public txt)",
            "https://raw.githubusercontent.com/shortthirdman/stoic-quotes/main/stoic-quotes.txt"),
        ("Motivational Quotes (public csv)",
            "https://raw.githubusercontent.com/akhiltak/inspirational-quotes/master/Quotes.csv"),
        ("Custom URL…", ""),
    };
}
