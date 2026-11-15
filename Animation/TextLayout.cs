// Animation/TextLayout.cs
// Chooses a font size for a quote on a given screen, measures it, and remembers the answer.
using System.Drawing;
using System.Drawing.Text;

namespace QuoteScreensaver.Animation;

/// <summary>The result of fitting one piece of text to one screen size.</summary>
internal readonly record struct FittedText(float FontPixels, FontStyle Style, SizeF Size);

/// <summary>
/// Font sizing and text measurement for quotes.
///
/// Sizes are fractions of the screen, in pixels, so a quote covers the same share
/// of a 4K monitor, a 1080p monitor and the small preview pane. Measuring is done
/// on one shared Graphics object and results are cached, so showing a quote again
/// (or toggling the author) costs nothing.
///
/// UI thread only.
/// </summary>
internal static class TextLayout
{
    /// <summary>Rendering hint used for both measuring and drawing — they must match.</summary>
    public const TextRenderingHint RenderingHint = TextRenderingHint.AntiAlias;

    /// <summary>Centered, word-wrapped. Shared by measuring and drawing.</summary>
    public static readonly StringFormat Format = new()
    {
        Alignment     = StringAlignment.Center,
        LineAlignment = StringAlignment.Near,
        Trimming      = StringTrimming.Word,
    };

    // Text block may use up to this share of the screen.
    private const float MaxWidthFraction  = 0.62f;
    private const float MaxHeightFraction = 0.36f;

    // Font heights to try, largest first, as a fraction of the screen basis.
    // On a 1080p screen these are about 69, 58, 48, 40, 35, 29 and 24 px.
    private static readonly float[] SizeFractions = { 0.064f, 0.054f, 0.044f, 0.037f, 0.032f, 0.027f, 0.022f };
    private const float ItalicFromFraction = 0.032f;   // the five largest sizes are italic
    private const float MinFontPixels      = 6f;

    private const int MaxCacheEntries = 256;
    private static readonly Dictionary<(string Text, string Family, int Width, int Height), FittedText> _cache = new();

    private static readonly Bitmap   _scratch  = new(1, 1);
    private static readonly Graphics _measurer = CreateMeasurer();

    private static Graphics CreateMeasurer()
    {
        var g = Graphics.FromImage(_scratch);
        g.TextRenderingHint = RenderingHint;
        return g;
    }

    /// <summary>
    /// The length that font sizes scale with: the screen height, capped for very
    /// wide or portrait screens so text is sized by the shorter usable dimension.
    /// </summary>
    public static float ScreenBasis(SizeF screen) =>
        Math.Max(1f, Math.Min(screen.Height, screen.Width * 9f / 16f));

    /// <summary>Largest font from the ladder at which <paramref name="text"/> fits the screen.</summary>
    public static FittedText Fit(string text, string fontFamily, SizeF screen)
    {
        var key = (text, fontFamily, (int)screen.Width, (int)screen.Height);
        if (_cache.TryGetValue(key, out var cached)) return cached;

        float basis = ScreenBasis(screen);
        int   maxW  = Math.Max(1, (int)(screen.Width * MaxWidthFraction));
        float maxH  = screen.Height * MaxHeightFraction;

        FittedText result = default;
        bool fits = false;

        foreach (var fraction in SizeFractions)
        {
            var style = fraction >= ItalicFromFraction ? FontStyle.Italic : FontStyle.Regular;
            result = Measure(text, fontFamily, Math.Max(MinFontPixels, basis * fraction), style, maxW);
            if (result.Size.Height <= maxH) { fits = true; break; }
        }

        // Very long quotes: keep shrinking below the ladder until they fit.
        while (!fits && result.FontPixels > MinFontPixels)
        {
            result = Measure(text, fontFamily, Math.Max(MinFontPixels, result.FontPixels * 0.88f),
                             FontStyle.Regular, maxW);
            fits = result.Size.Height <= maxH;
        }

        if (_cache.Count >= MaxCacheEntries) _cache.Clear();
        _cache[key] = result;
        return result;
    }

    public static Font CreateFont(string fontFamily, FittedText layout) =>
        new(fontFamily, layout.FontPixels, layout.Style, GraphicsUnit.Pixel);

    private static FittedText Measure(string text, string fontFamily, float pixels, FontStyle style, int maxWidth)
    {
        using var font = new Font(fontFamily, pixels, style, GraphicsUnit.Pixel);
        var size = _measurer.MeasureString(text, font, maxWidth, Format);

        // A little slack so the last line and italic overhang are never clipped.
        return new FittedText(pixels, style,
            new SizeF((float)Math.Ceiling(size.Width) + 2f, (float)Math.Ceiling(size.Height + pixels * 0.1f)));
    }
}
