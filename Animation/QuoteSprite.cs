// Animation/QuoteSprite.cs
// A single animated quote with physics, fade lifecycle, and self-contained rendering.
using System.Drawing;
using System.Drawing.Drawing2D;
using QuoteScreensaver.Models;

namespace QuoteScreensaver.Animation;

/// <summary>
/// Represents one floating quote on screen. Handles its own movement,
/// bouncing, fade lifecycle, and drawing.
/// </summary>
public sealed class QuoteSprite
{
    // ── Data ──────────────────────────────────────────────────────────────────
    public Quote Quote     { get; }
    public string DisplayText { get; private set; }

    // ── Physics ───────────────────────────────────────────────────────────────
    public PointF Position { get; set; }     // top-left of text block, in screen pixels
    public PointF Velocity { get; set; }     // pixels per second

    // ── Visual ───────────────────────────────────────────────────────────────
    /// <summary>Current opacity, 0..1. Applied as alpha when drawing.</summary>
    public float Alpha     { get; set; } = 0f;
    public FadeState State { get; private set; } = FadeState.Hidden;
    /// <summary>Seconds spent in the current <see cref="FadeState"/>.</summary>
    public float StateTimer { get; private set; }

    public Font    Font    { get; private set; }
    public SizeF   Size    { get; private set; }   // pre-measured bounding box of the text

    // ── Stored for re-measurement on text change ──────────────────────────────
    private readonly RectangleF _screenBounds;
    private readonly string     _fontFamily;
    private float               _shadowOffset;

    // ── Derived ───────────────────────────────────────────────────────────────
    public RectangleF Bounds => new(Position, Size);
    public bool IsFullyHidden  => State == FadeState.Hidden;
    public bool IsFullyVisible => State == FadeState.Visible;

    // ── Constructor ───────────────────────────────────────────────────────────

    /// <param name="quote">The quote to display.</param>
    /// <param name="showAuthor">Whether to append "— Author" below the text.</param>
    /// <param name="screenBounds">Full screen rectangle (used to compute font + initial position).</param>
    /// <param name="speedPixelsPerSec">Base movement speed.</param>
    /// <param name="fontFamily">Font family name.</param>
    public QuoteSprite(Quote quote, bool showAuthor, RectangleF screenBounds,
                       float speedPixelsPerSec, string fontFamily)
    {
        Quote         = quote;
        _screenBounds = screenBounds;
        _fontFamily   = fontFamily;
        DisplayText   = quote.GetDisplayText(showAuthor);

        // ── Choose font size for this quote on this screen, and measure it ──
        Font = ApplyLayout();

        // ── Random starting position (fully on-screen) ────────────────────
        float margin = TextLayout.ScreenBasis(screenBounds.Size) * 0.037f;
        float x = Random.Shared.NextSingle() * Math.Max(1, screenBounds.Width  - Size.Width  - margin * 2) + margin;
        float y = Random.Shared.NextSingle() * Math.Max(1, screenBounds.Height - Size.Height - margin * 2) + margin;
        Position = new PointF(x, y);

        // ── Random velocity direction with constant speed ──────────────────
        double angle = Random.Shared.NextDouble() * Math.PI * 2;
        float speed  = speedPixelsPerSec * (0.7f + Random.Shared.NextSingle() * 0.6f);
        Velocity = new PointF((float)Math.Cos(angle) * speed, (float)Math.Sin(angle) * speed);
    }

    // ── Public API ────────────────────────────────────────────────────────────

    public void StartFadeIn()
    {
        State      = FadeState.FadingIn;
        StateTimer = 0f;
        Alpha      = 0f;
    }

    public void StartFadeOut()
    {
        if (State == FadeState.FadingOut || State == FadeState.Hidden) return;
        State      = FadeState.FadingOut;
        StateTimer = 0f;
    }

    public void RefreshDisplayText(bool showAuthor)
    {
        DisplayText = Quote.GetDisplayText(showAuthor);
        Font.Dispose();
        Font = ApplyLayout();
    }

    /// <summary>Looks up (or computes) the layout for the current text and creates its font.</summary>
    private Font ApplyLayout()
    {
        var layout    = TextLayout.Fit(DisplayText, _fontFamily, _screenBounds.Size);
        Size          = layout.Size;
        _shadowOffset = Math.Max(1f, layout.FontPixels * 0.045f);
        return TextLayout.CreateFont(_fontFamily, layout);
    }

    /// <summary>
    /// Advances physics and fade; call once per frame with elapsed seconds.
    /// </summary>
    /// <param name="dt">Delta time in seconds.</param>
    /// <param name="screenBounds">Screen area to bounce within.</param>
    /// <param name="fadeDuration">Duration of each fade phase in seconds.</param>
    /// <param name="others">Other sprites for collision detection.</param>
    /// <param name="enableCollisions">Whether inter-sprite collisions are active.</param>
    public void Update(float dt, RectangleF screenBounds, float fadeDuration,
                       IReadOnlyList<QuoteSprite> others, bool enableCollisions)
    {
        if (State == FadeState.Hidden) return;

        UpdateFade(dt, fadeDuration);
        UpdatePhysics(dt, screenBounds);

        if (enableCollisions)
            ResolveCollisions(others);
    }

    /// <summary>Draws the sprite onto <paramref name="g"/>.</summary>
    public void Draw(Graphics g, Color baseTextColor, bool showShadow)
    {
        if (State == FadeState.Hidden || Alpha <= 0.004f) return;

        int a = (int)(Alpha * 255f);
        a = Math.Clamp(a, 0, 255);

        var textBrushColor = Color.FromArgb(a, baseTextColor.R, baseTextColor.G, baseTextColor.B);

        var rect = new RectangleF(Position.X, Position.Y, Size.Width, Size.Height);

        // Plain anti-aliasing, no grid fitting: glyphs are placed at fractional
        // pixel positions, so slowly drifting text glides instead of shimmering,
        // and translucent (fading) text has no ClearType colour fringes.
        g.TextRenderingHint = TextLayout.RenderingHint;
        g.SmoothingMode     = SmoothingMode.AntiAlias;

        if (showShadow)
        {
            int sa = (int)(Alpha * 140f);
            var shadowColor = Color.FromArgb(Math.Clamp(sa, 0, 255), 0, 0, 0);
            using var shadowBrush = new SolidBrush(shadowColor);
            var shadowRect = new RectangleF(rect.X + _shadowOffset, rect.Y + _shadowOffset, rect.Width, rect.Height);
            g.DrawString(DisplayText, Font, shadowBrush, shadowRect, TextLayout.Format);
        }

        using var textBrush = new SolidBrush(textBrushColor);
        g.DrawString(DisplayText, Font, textBrush, rect, TextLayout.Format);
    }

    // ── Private helpers ───────────────────────────────────────────────────────

    private void UpdateFade(float dt, float fadeDuration)
    {
        StateTimer += dt;

        switch (State)
        {
            case FadeState.FadingIn:
                Alpha = Math.Min(1f, StateTimer / fadeDuration);
                if (Alpha >= 1f) { Alpha = 1f; State = FadeState.Visible; StateTimer = 0f; }
                break;

            case FadeState.FadingOut:
                Alpha = Math.Max(0f, 1f - StateTimer / fadeDuration);
                if (Alpha <= 0f) { Alpha = 0f; State = FadeState.Hidden; StateTimer = 0f; }
                break;
        }
    }

    private void UpdatePhysics(float dt, RectangleF screen)
    {
        var newX = Position.X + Velocity.X * dt;
        var newY = Position.Y + Velocity.Y * dt;
        var vx   = Velocity.X;
        var vy   = Velocity.Y;

        // Bounce off left/right edges
        if (newX < 0f)                              { newX = 0f; vx = Math.Abs(vx); }
        if (newX + Size.Width > screen.Width)       { newX = screen.Width - Size.Width; vx = -Math.Abs(vx); }

        // Bounce off top/bottom edges
        if (newY < 0f)                              { newY = 0f; vy = Math.Abs(vy); }
        if (newY + Size.Height > screen.Height)     { newY = screen.Height - Size.Height; vy = -Math.Abs(vy); }

        Position = new PointF(newX, newY);
        Velocity = new PointF(vx, vy);
    }

    private void ResolveCollisions(IReadOnlyList<QuoteSprite> others)
    {
        foreach (var other in others)
        {
            if (other == this || other.State == FadeState.Hidden) continue;

            var myBounds    = Bounds;
            var otherBounds = other.Bounds;

            if (!myBounds.IntersectsWith(otherBounds)) continue;

            // Simple elastic collision: exchange velocity components
            // Push sprites apart along the axis of least penetration
            float overlapX = Math.Min(myBounds.Right,  otherBounds.Right)  - Math.Max(myBounds.Left, otherBounds.Left);
            float overlapY = Math.Min(myBounds.Bottom, otherBounds.Bottom) - Math.Max(myBounds.Top,  otherBounds.Top);

            if (overlapX < overlapY)
            {
                // Horizontal collision — exchange X velocities, nudge apart
                var vx1 = Velocity.X;
                var vx2 = other.Velocity.X;
                Velocity       = new PointF(vx2 * 0.9f, Velocity.Y);
                other.Velocity = new PointF(vx1 * 0.9f, other.Velocity.Y);
                float nudge = overlapX / 2f + 1f;
                Position       = new PointF(Position.X       + (vx1 >= 0 ? -nudge : nudge), Position.Y);
                other.Position = new PointF(other.Position.X + (vx2 >= 0 ? -nudge : nudge), other.Position.Y);
            }
            else
            {
                // Vertical collision — exchange Y velocities, nudge apart
                var vy1 = Velocity.Y;
                var vy2 = other.Velocity.Y;
                Velocity       = new PointF(Velocity.X,       vy2 * 0.9f);
                other.Velocity = new PointF(other.Velocity.X, vy1 * 0.9f);
                float nudge = overlapY / 2f + 1f;
                Position       = new PointF(Position.X, Position.Y       + (vy1 >= 0 ? -nudge : nudge));
                other.Position = new PointF(other.Position.X, other.Position.Y + (vy2 >= 0 ? -nudge : nudge));
            }
        }
    }
}
