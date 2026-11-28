// Services/QuoteParser.cs
// Turns the text of a .txt or .csv quote file into Quote objects. No file or network access.
using QuoteScreensaver.Models;

namespace QuoteScreensaver.Services;

/// <summary>
/// Parses quote files that are already in memory.
///
/// .txt — one quote per non-empty line; lines starting with # are comments.
///        An author may follow the quote after " -- ", " — ", " – " or " - ".
/// .csv — columns Quote, Author, Source (Author and Source optional). A header row
///        is optional; when present, columns may be in any order.
/// </summary>
internal static class QuoteParser
{
    /// <summary>Parses <paramref name="content"/> according to the file extension (".csv" or anything else = text).</summary>
    public static List<Quote> Parse(string content, string extension, string sourceName) =>
        string.Equals(extension, ".csv", StringComparison.OrdinalIgnoreCase)
            ? ParseCsv(content, sourceName)
            : ParseTxt(content, sourceName);

    // ── Plain text ────────────────────────────────────────────────────────────

    // Checked together; the LAST one on the line wins, so dashes inside the quote are safe.
    private static readonly string[] AuthorSeparators = { " -- ", " — ", " – ", " - " };
    private const int MaxAuthorLength = 80;

    public static List<Quote> ParseTxt(string content, string sourceName)
    {
        var quotes = new List<Quote>();
        if (string.IsNullOrEmpty(content)) return quotes;

        foreach (var raw in content.Split('\n'))
        {
            var line = raw.Trim().TrimStart('﻿').Trim();
            if (line.Length == 0 || line[0] == '#') continue;

            var (text, author) = SplitAuthor(line);
            text = StripOuterQuotes(text);
            if (text.Length == 0) continue;

            quotes.Add(new Quote { Text = text, Author = author, SourceName = sourceName });
        }
        return quotes;
    }

    /// <summary>
    /// Splits "quote — Author" at the last separator on the line. Returns the whole
    /// line as the quote when what follows the separator does not look like a name.
    /// </summary>
    internal static (string Text, string Author) SplitAuthor(string line)
    {
        int bestIndex = -1, bestLength = 0;
        foreach (var sep in AuthorSeparators)
        {
            int i = line.LastIndexOf(sep, StringComparison.Ordinal);
            if (i > bestIndex) { bestIndex = i; bestLength = sep.Length; }
        }

        if (bestIndex <= 0) return (line, string.Empty);

        var text   = line[..bestIndex].Trim();
        var author = line[(bestIndex + bestLength)..].Trim();

        if (text.Length == 0 || !LooksLikeAuthor(author)) return (line, string.Empty);
        return (text, author);
    }

    private static bool LooksLikeAuthor(string candidate)
    {
        if (candidate.Length == 0 || candidate.Length > MaxAuthorLength) return false;

        // The tail of a sentence ("— you're closer than you think.") is not a name.
        char last = candidate[^1];
        if (last is '!' or '?' or '"' or '”') return false;
        if (last == '.')
        {
            // Allow abbreviations and initials: "Jr.", "Sr.", "St.", "J.R.R."
            int space = candidate.LastIndexOf(' ');
            var lastWord = candidate[(space + 1)..^1];
            if (lastWord.Length > 3 && !lastWord.Contains('.')) return false;
        }
        return true;
    }

    // ── CSV ───────────────────────────────────────────────────────────────────

    private static readonly HashSet<string> QuoteHeaders = new(StringComparer.OrdinalIgnoreCase)
        { "quote", "quotes", "text", "quotation", "saying", "verse" };
    private static readonly HashSet<string> AuthorHeaders = new(StringComparer.OrdinalIgnoreCase)
        { "author", "authors", "by", "attribution", "speaker" };
    private static readonly HashSet<string> SourceHeaders = new(StringComparer.OrdinalIgnoreCase)
        { "source", "citation", "reference", "work", "book" };

    public static List<Quote> ParseCsv(string content, string sourceName)
    {
        var quotes = new List<Quote>();
        var rows = CsvParser.Parse(content);
        if (rows.Count == 0) return quotes;

        // Default layout when there is no header row.
        int quoteCol = 0, authorCol = 1, sourceCol = 2;
        int firstData = 0;

        if (TryReadHeader(rows[0], out int hq, out int ha, out int hs))
        {
            (quoteCol, authorCol, sourceCol) = (hq, ha, hs);
            firstData = 1;
        }

        for (int r = firstData; r < rows.Count; r++)
        {
            var row = rows[r];
            var text = StripOuterQuotes(Cell(row, quoteCol));
            if (text.Length == 0) continue;

            quotes.Add(new Quote
            {
                Text       = text,
                Author     = Cell(row, authorCol),
                Source     = Cell(row, sourceCol),
                SourceName = sourceName,
            });
        }
        return quotes;
    }

    /// <summary>
    /// A row is a header only when a cell is EXACTLY a known column name
    /// ("Quote", "Text", "Author"…). A quote that merely contains one of those
    /// words is data, not a header.
    /// </summary>
    private static bool TryReadHeader(List<string> row, out int quoteCol, out int authorCol, out int sourceCol)
    {
        quoteCol = authorCol = sourceCol = -1;

        for (int i = 0; i < row.Count; i++)
        {
            var cell = row[i].Trim();
            if      (quoteCol  < 0 && QuoteHeaders.Contains(cell))  quoteCol  = i;
            else if (authorCol < 0 && AuthorHeaders.Contains(cell)) authorCol = i;
            else if (sourceCol < 0 && SourceHeaders.Contains(cell)) sourceCol = i;
        }

        if (quoteCol < 0)
        {
            // "Saying,Author"-style header with an unknown name for the quote column:
            // accept it only if another column is clearly named, and take the first
            // column that is not author/source as the quote.
            if (authorCol < 0 || row.Count < 2) return false;
            for (int i = 0; i < row.Count; i++)
                if (i != authorCol && i != sourceCol) { quoteCol = i; break; }
            if (quoteCol < 0) return false;
        }
        return true;
    }

    private static string Cell(List<string> row, int index) =>
        index >= 0 && index < row.Count ? row[index].Trim() : string.Empty;

    // ── Shared ────────────────────────────────────────────────────────────────

    /// <summary>
    /// Removes one pair of wrapping quotation marks ("…" or “…”), since the
    /// screensaver adds its own. Left alone when the text has quotes inside it,
    /// e.g. <c>"Go," he said, "now."</c>
    /// </summary>
    internal static string StripOuterQuotes(string text)
    {
        text = text.Trim();
        if (text.Length < 2) return text;

        bool opens  = text[0]  is '"' or '“';
        bool closes = text[^1] is '"' or '”';
        if (!opens || !closes) return text;

        var inner = text[1..^1];
        if (inner.IndexOfAny(new[] { '"', '“', '”' }) >= 0) return text;
        return inner.Trim();
    }
}
