// Models/Quote.cs
// Represents a single quotation with optional attribution.
namespace QuoteScreensaver.Models;

/// <summary>A single quotation with text, optional author and optional source citation.</summary>
public sealed class Quote
{
    /// <summary>The quote body text.</summary>
    public string Text { get; init; } = string.Empty;

    /// <summary>The author / speaker. Empty string means no attribution.</summary>
    public string Author { get; init; } = string.Empty;

    /// <summary>
    /// Optional citation — the work, letter, or passage the quote comes from
    /// (e.g. "Confessions I.1"). Empty string means no citation.
    /// </summary>
    public string Source { get; init; } = string.Empty;

    /// <summary>Which quote set this quote belongs to (for filtering).</summary>
    public string SourceName { get; init; } = string.Empty;

    /// <summary>Returns true if an author name is present.</summary>
    public bool HasAuthor => !string.IsNullOrWhiteSpace(Author);

    /// <summary>Returns true if a source citation is present.</summary>
    public bool HasSource => !string.IsNullOrWhiteSpace(Source);

    /// <summary>"Author, Source", or whichever of the two is present. Empty if neither.</summary>
    public string Attribution =>
        HasAuthor && HasSource ? $"{Author}, {Source}"
        : HasAuthor            ? Author
        : HasSource            ? Source
        :                        string.Empty;

    /// <summary>Full display text including attribution when enabled.</summary>
    public string GetDisplayText(bool showAuthor)
    {
        var attribution = showAuthor ? Attribution : string.Empty;
        return attribution.Length > 0 ? $"“{Text}”\n— {attribution}" : $"“{Text}”";
    }

    public override string ToString() =>
        Attribution.Length > 0 ? $"\"{Text}\" — {Attribution}" : $"\"{Text}\"";
}
