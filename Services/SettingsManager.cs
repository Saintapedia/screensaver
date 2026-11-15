// Services/SettingsManager.cs
// Persists AppSettings as JSON in %AppData%\QuoteScreensaver\settings.json.
using System.Text.Json;
using QuoteScreensaver.Models;

namespace QuoteScreensaver.Services;

/// <summary>
/// Loads and saves <see cref="AppSettings"/> to the user's AppData folder.
/// Whatever is loaded is validated (<see cref="AppSettings.Normalize"/>); a file
/// that cannot be read at all is set aside as <c>settings.bad.json</c> and
/// replaced with defaults.
/// </summary>
public sealed class SettingsManager
{
    private static readonly JsonSerializerOptions _jsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
    };

    /// <param name="settingsDirectory">
    /// Override for the settings folder (tests). Null = %AppData%\QuoteScreensaver.
    /// </param>
    public SettingsManager(string? settingsDirectory = null)
    {
        SettingsDirectory = settingsDirectory ??
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                         "QuoteScreensaver");
    }

    /// <summary>Full path to the settings directory.</summary>
    public string SettingsDirectory { get; }

    /// <summary>Full path to the settings JSON file.</summary>
    public string SettingsFilePath => Path.Combine(SettingsDirectory, "settings.json");

    /// <summary>Full path to the GitHub quote cache directory.</summary>
    public string CacheDirectory => Path.Combine(SettingsDirectory, "cache");

    /// <summary>Default folder for the user's own .txt / .csv quote files.</summary>
    public string QuotesDirectory => Path.Combine(SettingsDirectory, "quotes");

    /// <summary>Loads settings from disk; returns defaults if file doesn't exist.</summary>
    public AppSettings Load()
    {
        AppSettings? settings = null;

        try
        {
            if (File.Exists(SettingsFilePath))
            {
                var json = File.ReadAllText(SettingsFilePath);
                settings = JsonSerializer.Deserialize<AppSettings>(json, _jsonOptions);
            }
        }
        catch (Exception ex)
        {
            Log.Error("Settings", $"Cannot read {SettingsFilePath}; using defaults", ex);
            SetAsideUnreadableFile();
        }

        settings ??= new AppSettings();
        settings.Normalize();

        // An empty folder, or one inside the Windows directory (an installed .scr
        // lives in System32, which older versions used as the default), means
        // "use the per-user quotes folder".
        if (settings.LocalQuotesFolder.Length == 0 || IsInsideWindowsDirectory(settings.LocalQuotesFolder))
            settings.LocalQuotesFolder = QuotesDirectory;

        return settings;
    }

    /// <summary>Validates and saves settings to disk. Creates the directory if necessary.</summary>
    public void Save(AppSettings settings)
    {
        try
        {
            settings.Normalize();
            Directory.CreateDirectory(SettingsDirectory);
            var json = JsonSerializer.Serialize(settings, _jsonOptions);

            // Write to a temp file first so a crash cannot leave a half-written settings file.
            var tmp = SettingsFilePath + ".tmp";
            File.WriteAllText(tmp, json);
            File.Move(tmp, SettingsFilePath, overwrite: true);
        }
        catch (Exception ex)
        {
            Log.Error("Settings", $"Cannot save {SettingsFilePath}", ex);
        }
    }

    /// <summary>Ensures the settings, cache and quotes directories exist.</summary>
    public void EnsureDirectoriesExist()
    {
        try
        {
            Directory.CreateDirectory(SettingsDirectory);
            Directory.CreateDirectory(CacheDirectory);
            Directory.CreateDirectory(QuotesDirectory);
        }
        catch (Exception ex)
        {
            Log.Error("Settings", $"Cannot create {SettingsDirectory}", ex);
        }
    }

    private void SetAsideUnreadableFile()
    {
        try
        {
            var bad = Path.Combine(SettingsDirectory, "settings.bad.json");
            File.Move(SettingsFilePath, bad, overwrite: true);
        }
        catch
        {
            // Best effort — the next Save overwrites the file anyway.
        }
    }

    internal static bool IsInsideWindowsDirectory(string folder)
    {
        var windows = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
        if (string.IsNullOrEmpty(windows)) return false; // not on Windows

        try
        {
            var full = Path.GetFullPath(folder).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            var root = Path.GetFullPath(windows).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            return full.Equals(root, StringComparison.OrdinalIgnoreCase) ||
                   full.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
        }
        catch
        {
            return false;
        }
    }
}
