// Services/LocalQuoteLoader.cs
// Scans a folder for .txt and .csv quote files and parses them into QuoteSets.
using QuoteScreensaver.Models;

namespace QuoteScreensaver.Services;

/// <summary>
/// Loads quotes from local .txt and .csv files. See <see cref="QuoteParser"/>
/// for the format rules.
/// </summary>
public sealed class LocalQuoteLoader
{
    /// <summary>Files larger than this are assumed not to be quote lists and are skipped.</summary>
    private const long MaxFileBytes = 5 * 1024 * 1024;

    /// <summary>
    /// Loads all .txt and .csv files from the given folder as separate QuoteSets.
    /// Returns an empty list if the folder doesn't exist or has no matching files.
    /// </summary>
    public IReadOnlyList<QuoteSet> LoadFromFolder(string folderPath)
    {
        if (string.IsNullOrWhiteSpace(folderPath) || !Directory.Exists(folderPath))
            return Array.Empty<QuoteSet>();

        var sets = new List<QuoteSet>();

        IEnumerable<string> files;
        try
        {
            files = Directory.EnumerateFiles(folderPath, "*.*")
                             .Where(IsQuoteFile)
                             .OrderBy(f => f, StringComparer.OrdinalIgnoreCase)
                             .ToList();
        }
        catch (Exception ex)
        {
            Log.Error("Local", $"Cannot list {folderPath}", ex);
            return sets;
        }

        foreach (var filePath in files)
        {
            try
            {
                if (new FileInfo(filePath).Length > MaxFileBytes)
                {
                    Log.Warn("Local", $"Skipping {filePath}: larger than {MaxFileBytes / (1024 * 1024)} MB");
                    continue;
                }

                var set = LoadFile(filePath);
                if (!set.IsEmpty) sets.Add(set);
            }
            catch (Exception ex)
            {
                Log.Error("Local", $"Skipping {filePath}", ex);
            }
        }

        return sets;
    }

    /// <summary>Loads a single .txt or .csv file into a QuoteSet.</summary>
    public QuoteSet LoadFile(string filePath)
    {
        var name    = Path.GetFileNameWithoutExtension(filePath);
        var content = File.ReadAllText(filePath);

        return new QuoteSet
        {
            Name       = name,
            SourcePath = filePath,
            Origin     = QuoteSetOrigin.Local,
            Quotes     = QuoteParser.Parse(content, Path.GetExtension(filePath), name),
            LoadedAt   = DateTime.UtcNow,
        };
    }

    private static bool IsQuoteFile(string path) =>
        path.EndsWith(".txt", StringComparison.OrdinalIgnoreCase) ||
        path.EndsWith(".csv", StringComparison.OrdinalIgnoreCase);
}
