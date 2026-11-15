// Forms/ScreensaverForm.cs
// Full-screen double-buffered screensaver form; frames are paced by FrameClock.
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using QuoteScreensaver.Animation;
using QuoteScreensaver.Models;
using QuoteScreensaver.Services;

namespace QuoteScreensaver.Forms;

/// <summary>
/// Full-screen screensaver window.  One instance per physical monitor.
/// The <paramref name="isPrimary"/> instance owns quote loading and cursor lifecycle.
/// Each instance has its own <see cref="AnimationEngine"/>; they share a
/// <see cref="QuoteSetManager"/> so all monitors draw from the same quote pool.
/// </summary>
public sealed class ScreensaverForm : Form
{
    // ── P/Invoke ──────────────────────────────────────────────────────────────
    [DllImport("user32.dll")] private static extern bool GetClientRect(nint hwnd, out RECT rc);
    [DllImport("user32.dll")] private static extern bool SetWindowPos(
        nint hWnd, nint hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);

    [StructLayout(LayoutKind.Sequential)]
    private struct RECT { public int Left, Top, Right, Bottom; }
    private const uint SWP_NOZORDER    = 0x0004;
    private const uint SWP_SHOWWINDOW  = 0x0040;
    private static readonly nint HWND_TOPMOST = new(-1);

    // ── Fields ────────────────────────────────────────────────────────────────
    private readonly AppSettings      _settings;
    private readonly QuoteSetManager  _quoteManager;
    private readonly AnimationEngine  _engine;
    private FrameClock?               _frameClock;
    private readonly bool             _isPrimary;
    private readonly bool             _isPreview;
    private readonly nint             _previewHwnd;

    private Point _lastMouse;
    private bool  _firstMouseEvent = true;
    private bool  _exitRequested   = false;
    private int   _cursorHidden    = 0;

    // ── Constructor ───────────────────────────────────────────────────────────

    /// <param name="screen">The monitor to cover (null in preview mode).</param>
    /// <param name="settings">App settings.</param>
    /// <param name="quoteManager">Quote source manager.</param>
    /// <param name="isPrimary">True for the form that owns the engine / cursor.</param>
    /// <param name="previewHwnd">Non-zero handle for /p preview mode.</param>
    public ScreensaverForm(
        Screen?          screen,
        AppSettings      settings,
        QuoteSetManager  quoteManager,
        bool             isPrimary,
        nint             previewHwnd = 0)
    {
        _settings     = settings;
        _quoteManager = quoteManager;
        _isPrimary    = isPrimary;
        _isPreview    = previewHwnd != 0;
        _previewHwnd  = previewHwnd;

        _engine = new AnimationEngine(settings, quoteManager);

        // ── Form style ────────────────────────────────────────────────────────
        SetStyle(ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.AllPaintingInWmPaint  |
                 ControlStyles.UserPaint, true);
        UpdateStyles();

        BackColor        = settings.BackgroundColor;
        FormBorderStyle  = FormBorderStyle.None;
        ShowInTaskbar    = false;
        TopMost          = !_isPreview;
        Text             = "Saintapedia Quote Screensaver";
        // Cursor hidden in OnLoad via Win32 ShowCursor(false) — no Cursors.None in WinForms

        if (!_isPreview && screen != null)
        {
            // Cover the exact physical screen bounds (handles per-monitor DPI)
            Bounds = screen.Bounds;
        }
    }


    // ── Lifetime ──────────────────────────────────────────────────────────────

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);

        if (_isPreview)
        {
            // Size ourselves to fill the preview pane exactly
            if (GetClientRect(_previewHwnd, out var rc))
            {
                SetWindowPos(Handle, IntPtr.Zero, 0, 0,
                    rc.Right - rc.Left, rc.Bottom - rc.Top,
                    SWP_NOZORDER | SWP_SHOWWINDOW);
            }
        }
        else
        {
            if (_isPrimary)
            {
                // Make this window the topmost on its screen (workaround for taskbar coverage)
                SetWindowPos(Handle, HWND_TOPMOST, Left, Top, Width, Height, SWP_SHOWWINDOW);
                // Hide mouse cursor (only once — WinAPI ref-counts ShowCursor)
                while (ShowCursor(false) >= 0) _cursorHidden++;
            }
        }

        _lastMouse = Cursor.Position;

        // Load quotes before initialising the engine so the first SpawnGroup has data
        if (_isPrimary) _quoteManager.InitializeSync();

        // Initialise the animation engine with our client rectangle
        var bounds = new RectangleF(0, 0, ClientSize.Width, ClientSize.Height);
        _engine.Initialize(bounds);

        // Start the frame loop only now that the window handle exists
        _frameClock = new FrameClock(this, _settings.TargetFps, FrameTick);
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        _frameClock?.Dispose();
        _frameClock = null;

        if (_isPrimary && _cursorHidden > 0)
        {
            for (int i = 0; i < _cursorHidden; i++) ShowCursor(true);
        }

        _engine.Dispose();
        base.OnFormClosed(e);
    }

    // ── P/Invoke ShowCursor ───────────────────────────────────────────────────
    [DllImport("user32.dll")] private static extern int ShowCursor(bool bShow);

    // ── Animation loop ────────────────────────────────────────────────────────

    private void FrameTick()
    {
        if (IsDisposed) return;
        if (_exitRequested) { Close(); return; }

        if (_engine.Update()) Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.CompositingQuality = CompositingQuality.HighQuality;
        g.SmoothingMode      = SmoothingMode.AntiAlias;
        _engine.Draw(g, ClientRectangle);
    }

    // ── Input ─────────────────────────────────────────────────────────────────

    protected override void OnMouseMove(MouseEventArgs e)
    {
        if (_isPreview) { base.OnMouseMove(e); return; }

        // Swallow the spurious first move event (Windows fires one on window creation)
        if (_firstMouseEvent) { _firstMouseEvent = false; _lastMouse = e.Location; return; }

        if (Math.Abs(e.X - _lastMouse.X) > 4 || Math.Abs(e.Y - _lastMouse.Y) > 4)
            _exitRequested = true;

        _lastMouse = e.Location;
        base.OnMouseMove(e);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (!_isPreview) _exitRequested = true;
        base.OnMouseDown(e);
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        if (!_isPreview) _exitRequested = true;
        base.OnMouseWheel(e);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (_isPreview) { base.OnKeyDown(e); return; }

        switch (e.KeyCode)
        {
            case Keys.Escape:
                _exitRequested = true;
                break;
            case Keys.Space:
            case Keys.Right:
                _engine.RequestNext();
                break;
            case Keys.Left:
                _engine.RequestPrevious();
                break;
            case Keys.P:
                _engine.TogglePause();
                break;
            case Keys.R:
                _engine.ReloadQuotes();
                break;
            case Keys.A:
                _engine.ToggleAuthor();
                break;
            case Keys.H:
                _engine.ToggleHelp();
                break;
            default:
                _exitRequested = true;
                break;
        }

        e.Handled = true;
        base.OnKeyDown(e);
    }

    // ── Resize (DPI change / resolution change while running) ─────────────────

    protected override void OnClientSizeChanged(EventArgs e)
    {
        base.OnClientSizeChanged(e);
        if (ClientSize.Width > 0 && ClientSize.Height > 0)
            _engine.UpdateBounds(new RectangleF(0, 0, ClientSize.Width, ClientSize.Height));
    }

    // ── CreateParams: WS_CHILD (preview), WS_EX_TOOLWINDOW (no taskbar) ────────
    // Must be set before the HWND is created, so CreateParams is the right hook.
    // Without WS_CHILD the reparented preview form paints to the desktop, not
    // the tiny pane Windows shows in Screen Saver Settings.

    protected override CreateParams CreateParams
    {
        get
        {
            var cp = base.CreateParams;
            if (_previewHwnd != 0)
            {
                cp.Parent  = _previewHwnd;  // embed in the Windows preview pane
                cp.Style  |= 0x40000000;    // WS_CHILD — required for child painting
            }
            else
            {
                // WS_EX_TOOLWINDOW: no taskbar entry or Alt-Tab appearance
                cp.ExStyle |= 0x00000080;
            }
            return cp;
        }
    }
}
