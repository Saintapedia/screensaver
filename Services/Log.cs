// Services/Log.cs
// Minimal file logger: %AppData%\QuoteScreensaver\log.txt, size-capped, never throws.
namespace QuoteScreensaver.Services;

/// <summary>
/// Appends timestamped lines to a small log file so problems in release builds
/// (failed downloads, unreadable files, crashes) can be diagnosed.
/// Does nothing until <see cref="Initialize"/> is called. Logging failures are swallowed —
/// a screensaver must never die because its log is unwritable.
/// </summary>
public static class Log
{
    private const long MaxBytes = 256 * 1024;
    private static readonly object _gate = new();
    private static string? _path;

    /// <summary>Full path of the current log file, or null if logging is off.</summary>
    public static string? FilePath { get { lock (_gate) return _path; } }

    /// <summary>Turns logging on, writing to <c>log.txt</c> in <paramref name="directory"/>.</summary>
    public static void Initialize(string directory)
    {
        lock (_gate)
        {
            try
            {
                Directory.CreateDirectory(directory);
                _path = Path.Combine(directory, "log.txt");
            }
            catch
            {
                _path = null;
            }
        }
    }

    public static void Info(string area, string message)  => Write("INFO ", area, message);
    public static void Warn(string area, string message)  => Write("WARN ", area, message);
    public static void Error(string area, string message, Exception? ex = null) =>
        Write("ERROR", area, ex is null ? message : $"{message}: {ex.GetType().Name}: {ex.Message}");

    private static void Write(string level, string area, string message)
    {
        System.Diagnostics.Debug.WriteLine($"[{area}] {message}");

        lock (_gate)
        {
            if (_path is null) return;
            try
            {
                var info = new FileInfo(_path);
                if (info.Exists && info.Length > MaxBytes)
                {
                    // Keep one previous file so the newest history always survives.
                    var old = Path.Combine(info.DirectoryName!, "log.old.txt");
                    File.Move(_path, old, overwrite: true);
                }

                File.AppendAllText(_path,
                    $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} {level} [{area}] {message}{Environment.NewLine}");
            }
            catch
            {
                // Never let logging break the app.
            }
        }
    }
}
