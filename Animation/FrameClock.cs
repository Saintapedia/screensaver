// Animation/FrameClock.cs
// Paces animation frames from the display's refresh instead of a coarse WM_TIMER.
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace QuoteScreensaver.Animation;

/// <summary>
/// Calls a tick handler on the UI thread at a steady frame rate.
///
/// A WinForms Timer is driven by WM_TIMER, which is low priority and rounded to
/// the ~15.6 ms system tick, so a "33 ms" timer delivers frames at uneven 31–47 ms
/// gaps. This clock instead waits on the desktop compositor's vertical blank
/// (DwmFlush) on a background thread and posts a tick whenever a frame interval
/// has elapsed, so frames land on display refreshes and motion is even.
/// If the compositor wait is unavailable (e.g. some remote sessions) it falls
/// back to sleeping.
/// </summary>
internal sealed class FrameClock : IDisposable
{
    [DllImport("dwmapi.dll")]
    private static extern int DwmFlush();

    private readonly Control _target;
    private readonly Action  _tick;
    private readonly double  _interval;     // seconds between frames
    private readonly Thread  _thread;

    private volatile bool _running = true;
    private int _tickPending;               // 1 while a posted tick has not run yet

    /// <param name="target">Control whose UI thread receives the ticks. Its handle must exist.</param>
    /// <param name="framesPerSecond">Target frame rate.</param>
    /// <param name="tick">Called on the UI thread once per frame.</param>
    public FrameClock(Control target, int framesPerSecond, Action tick)
    {
        _target   = target;
        _tick     = tick;
        _interval = 1.0 / Math.Clamp(framesPerSecond, 1, 240);

        _thread = new Thread(Run)
        {
            IsBackground = true,
            Name         = "QuoteScreensaver frame clock",
        };
        _thread.Start();
    }

    private void Run()
    {
        var clock = Stopwatch.StartNew();
        double lastFrame = 0;
        bool useCompositor = true;

        while (_running)
        {
            // ── Wait for the next display refresh ─────────────────────────────
            if (useCompositor)
            {
                double before = clock.Elapsed.TotalSeconds;
                int hr;
                try { hr = DwmFlush(); }
                catch (Exception) { hr = -1; }      // dwmapi missing

                if (hr != 0)
                {
                    useCompositor = false;
                }
                else if (clock.Elapsed.TotalSeconds - before < 0.001)
                {
                    // Returned at once (display asleep or composition paused):
                    // sleep instead, or this loop would spin a CPU core.
                    Thread.Sleep(10);
                }
            }

            if (!useCompositor)
                Thread.Sleep(Math.Max(1, (int)(_interval * 1000) - 2));

            // ── Enough time for a new frame? ──────────────────────────────────
            // The 2 ms tolerance stops refresh-rate jitter from skipping a whole refresh.
            double now = clock.Elapsed.TotalSeconds;
            if (now - lastFrame < _interval - 0.002) continue;
            lastFrame = now;

            // If the UI thread has not finished the previous tick, skip this one
            // rather than queueing frames it cannot keep up with.
            if (Interlocked.CompareExchange(ref _tickPending, 1, 0) != 0) continue;

            try
            {
                _target.BeginInvoke(OnTick);
            }
            catch (Exception ex) when (ex is InvalidOperationException or ObjectDisposedException)
            {
                return; // window is gone
            }
        }
    }

    private void OnTick()
    {
        Interlocked.Exchange(ref _tickPending, 0);
        if (_running) _tick();
    }

    public void Dispose()
    {
        _running = false; // the thread exits within one refresh; no need to block on it
    }
}
