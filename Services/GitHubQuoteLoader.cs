// Services/GitHubQuoteLoader.cs
// Downloads quotes from GitHub raw file URLs or folder API paths and caches them.
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using QuoteScreensaver.Models;

namespace QuoteScreensaver.Services;

/// <summary>
/// Downloads quote files from GitHub and caches them locally under
/// %AppData%\QuoteScreensaver\cache\.
///
/// Supported URL formats
///   1. Raw file:   https://raw.githubusercontent.com/user/repo/branch/path/file.txt
///   2. Blob URL:   https://github.com/user/repo/blob/branch/path/file.txt  (auto-converted)
///   3. Tree URL:   https://github.com/user/repo/tree/branch/path/           (folder listing)
///   4. Repo URL:   https://github.com/user/repo                             (root folder listing)
///   5. API URL:    https://api.github.com/repos/user/repo/contents/path/    (folder listing)
///
/// Caching
///   • A cached copy younger than the refresh interval is used without touching the network.
///   • An older copy is revalidated with its ETag (If-None-Match); "304 Not Modified"
///     costs no download and does not count against GitHub's API rate limit.
///   • If the network fails, the stale cached copy is used — for single files and folders alike.
/// </summary>
public sealed class GitHubQuoteLoader
{
    private const int MaxParallelDownloads = 4;

    private static readonly HttpClient _sharedHttp = CreateHttpClient(null);

    private readonly HttpClient _http;
    private readonly string _cacheDir;

    /// <param name="cacheDirectory">Folder for cached downloads (created if missing).</param>
    /// <param name="handler">Optional HTTP handler, for tests. Null = real network.</param>
    public GitHubQuoteLoader(string cacheDirectory, HttpMessageHandler? handler = null)
    {
        _cacheDir = cacheDirectory;
        _http     = handler is null ? _sharedHttp : CreateHttpClient(handler);
        Directory.CreateDirectory(_cacheDir);
    }

    // ── Public API ────────────────────────────────────────────────────────────

    /// <summary>
    /// Loads quotes from the given URL. Never throws for network or parse problems —
    /// it falls back to cached data and, failing that, returns an empty list.
    /// </summary>
    public async Task<IReadOnlyList<QuoteSet>> LoadAsync(
        string url,
        CacheRefreshInterval refreshInterval = CacheRefreshInterval.Daily,
        bool forceRefresh = false,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(url)) return Array.Empty<QuoteSet>();

        try
        {
            var normalised = NormaliseUrl(url);
            return IsFolderUrl(normalised)
                ? await LoadFolderAsync(normalised, refreshInterval, forceRefresh, ct).ConfigureAwait(false)
                : await LoadSingleFileAsync(normalised, refreshInterval, forceRefresh, ct).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            Log.Error("GitHub", $"Load failed for {url}", ex);
            return Array.Empty<QuoteSet>();
        }
    }

    /// <summary>Tests whether a URL is reachable. Returns null on success, error message on failure.</summary>
    public async Task<string?> TestConnectionAsync(string url, CancellationToken ct = default)
    {
        try
        {
            var normalised = NormaliseUrl(url);
            using var req  = new HttpRequestMessage(HttpMethod.Head, normalised);
            using var resp = await _http.SendAsync(req, HttpCompletionOption.ResponseHeadersRead, ct).ConfigureAwait(false);
            if (resp.IsSuccessStatusCode) return null;
            return $"HTTP {(int)resp.StatusCode} {resp.ReasonPhrase}";
        }
        catch (Exception ex)
        {
            return ex.Message;
        }
    }

    // ── Single file ───────────────────────────────────────────────────────────

    private async Task<IReadOnlyList<QuoteSet>> LoadSingleFileAsync(
        string rawUrl, CacheRefreshInterval interval, bool forceRefresh, CancellationToken ct)
    {
        var cacheFile = GetCacheFilePath(rawUrl, GetQuoteExtension(rawUrl));
        var content   = await FetchAsync(rawUrl, cacheFile, interval, forceRefresh, ct).ConfigureAwait(false);

        // Cached and freshly downloaded content go through the same parser, so the
        // set keeps its real name and GitHub origin either way.
        var set = ParseContent(rawUrl, content);
        return set is null ? Array.Empty<QuoteSet>() : new[] { set };
    }

    // ── Folder ────────────────────────────────────────────────────────────────

    private async Task<IReadOnlyList<QuoteSet>> LoadFolderAsync(
        string apiUrl, CacheRefreshInterval interval, bool forceRefresh, CancellationToken ct)
    {
        var listCacheFile = GetCacheFilePath(apiUrl, ".json");
        var json  = await FetchAsync(apiUrl, listCacheFile, interval, forceRefresh, ct).ConfigureAwait(false);
        var files = ParseDirectoryListing(json).Where(f => IsQuoteFile(f.Name)).ToList();

        // Download in parallel (bounded), but keep the folder's order in the result.
        using var gate = new SemaphoreSlim(MaxParallelDownloads);
        var tasks = files.Select(async file =>
        {
            await gate.WaitAsync(ct).ConfigureAwait(false);
            try
            {
                return await LoadSingleFileAsync(file.DownloadUrl, interval, forceRefresh, ct).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                Log.Error("GitHub", $"Skipping {file.Name}", ex);
                return (IReadOnlyList<QuoteSet>)Array.Empty<QuoteSet>();
            }
            finally
            {
                gate.Release();
            }
        }).ToList();

        var results = await Task.WhenAll(tasks).ConfigureAwait(false);
        return results.SelectMany(r => r).ToList();
    }

    // ── Fetch with cache, ETag revalidation and offline fallback ──────────────

    private async Task<string> FetchAsync(
        string url, string cacheFile, CacheRefreshInterval interval, bool forceRefresh, CancellationToken ct)
    {
        bool hasCache = File.Exists(cacheFile);

        if (hasCache && !forceRefresh && GetCacheAge(cacheFile) < GetMaxAge(interval))
            return await File.ReadAllTextAsync(cacheFile, ct).ConfigureAwait(false);

        var etagFile = cacheFile + ".etag";

        try
        {
            using var req = new HttpRequestMessage(HttpMethod.Get, url);
            if (hasCache && File.Exists(etagFile))
            {
                var etag = (await File.ReadAllTextAsync(etagFile, ct).ConfigureAwait(false)).Trim();
                if (etag.Length > 0) req.Headers.TryAddWithoutValidation("If-None-Match", etag);
            }

            using var resp = await _http.SendAsync(req, ct).ConfigureAwait(false);

            if (resp.StatusCode == HttpStatusCode.NotModified && hasCache)
            {
                // Unchanged upstream: restart the freshness clock, keep the cached copy.
                File.SetLastWriteTimeUtc(cacheFile, DateTime.UtcNow);
                return await File.ReadAllTextAsync(cacheFile, ct).ConfigureAwait(false);
            }

            resp.EnsureSuccessStatusCode();
            var content = await resp.Content.ReadAsStringAsync(ct).ConfigureAwait(false);

            // Write via a temp file so a crash mid-write cannot leave a truncated cache.
            var tmp = cacheFile + "." + Guid.NewGuid().ToString("N")[..8] + ".tmp";
            await File.WriteAllTextAsync(tmp, content, ct).ConfigureAwait(false);
            File.Move(tmp, cacheFile, overwrite: true);

            var newEtag = resp.Headers.ETag?.ToString();
            if (!string.IsNullOrEmpty(newEtag)) await File.WriteAllTextAsync(etagFile, newEtag, ct).ConfigureAwait(false);
            else if (File.Exists(etagFile)) File.Delete(etagFile);

            return content;
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !ct.IsCancellationRequested)
        {
            if (!hasCache) throw;

            Log.Warn("GitHub", $"Using cached copy of {url} ({ex.GetType().Name}: {ex.Message})");
            return await File.ReadAllTextAsync(cacheFile, ct).ConfigureAwait(false);
        }
    }

    // ── URL normalisation ─────────────────────────────────────────────────────

    /// <summary>
    /// Converts github.com blob / tree / repo URLs into the raw or API URL that
    /// actually serves the content. Other URLs are returned unchanged.
    /// </summary>
    /// <exception cref="FormatException">The text is not an absolute http(s) URL.</exception>
    internal static string NormaliseUrl(string url)
    {
        url = url.Trim();
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp))
            throw new FormatException($"Not a valid http(s) URL: {url}");

        bool isGitHubSite = uri.Host.Equals("github.com", StringComparison.OrdinalIgnoreCase) ||
                            uri.Host.Equals("www.github.com", StringComparison.OrdinalIgnoreCase);
        if (!isGitHubSite) return url; // already a raw or API URL (or another host)

        var segments = uri.AbsolutePath.Trim('/').Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (segments.Length < 2) return url;

        string user = segments[0], repo = segments[1];

        // https://github.com/user/repo → root folder listing (default branch)
        if (segments.Length == 2)
            return $"https://api.github.com/repos/{user}/{repo}/contents";

        // https://github.com/user/repo/blob/branch/path/file.txt
        //   → https://raw.githubusercontent.com/user/repo/branch/path/file.txt
        if (segments[2] == "blob" && segments.Length >= 5)
            return $"https://raw.githubusercontent.com/{user}/{repo}/{string.Join('/', segments[3..])}";

        // https://github.com/user/repo/tree/branch/path/
        //   → https://api.github.com/repos/user/repo/contents/path?ref=branch
        if (segments[2] == "tree" && segments.Length >= 4)
        {
            string branch  = segments[3];
            string apiPath = segments.Length > 4 ? "/" + string.Join('/', segments[4..]) : "";
            return $"https://api.github.com/repos/{user}/{repo}/contents{apiPath}?ref={branch}";
        }

        return url;
    }

    internal static bool IsFolderUrl(string url) =>
        Uri.TryCreate(url, UriKind.Absolute, out var uri) &&
        uri.Host.Equals("api.github.com", StringComparison.OrdinalIgnoreCase) &&
        uri.AbsolutePath.StartsWith("/repos/", StringComparison.OrdinalIgnoreCase) &&
        uri.AbsolutePath.Contains("/contents", StringComparison.OrdinalIgnoreCase);

    private static bool IsQuoteFile(string name) =>
        name.EndsWith(".txt", StringComparison.OrdinalIgnoreCase) ||
        name.EndsWith(".csv", StringComparison.OrdinalIgnoreCase);

    /// <summary>".csv" or ".txt", judged from the URL path (query string ignored).</summary>
    private static string GetQuoteExtension(string url)
    {
        var path = Uri.TryCreate(url, UriKind.Absolute, out var uri) ? uri.AbsolutePath : url;
        return path.EndsWith(".csv", StringComparison.OrdinalIgnoreCase) ? ".csv" : ".txt";
    }

    // ── GitHub API directory listing parser ───────────────────────────────────

    internal static List<(string Name, string DownloadUrl)> ParseDirectoryListing(string json)
    {
        var result = new List<(string, string)>();
        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;

            // GitHub returns an array for directory contents
            if (root.ValueKind != JsonValueKind.Array) return result;

            foreach (var item in root.EnumerateArray())
            {
                if (!item.TryGetProperty("type", out var typeEl)) continue;
                if (typeEl.GetString() != "file") continue;

                var name = item.TryGetProperty("name", out var n) ? n.GetString() ?? "" : "";
                var dl   = item.TryGetProperty("download_url", out var d) ? d.GetString() ?? "" : "";
                if (!string.IsNullOrEmpty(dl)) result.Add((name, dl));
            }
        }
        catch (Exception ex)
        {
            Log.Error("GitHub", "Directory listing is not valid JSON", ex);
        }
        return result;
    }

    // ── Cache helpers ─────────────────────────────────────────────────────────

    private string GetCacheFilePath(string url, string extension)
    {
        var bytes = System.Security.Cryptography.SHA256.HashData(
            System.Text.Encoding.UTF8.GetBytes(url));
        var hash = Convert.ToHexString(bytes)[..16];
        return Path.Combine(_cacheDir, hash + extension);
    }

    private static TimeSpan GetCacheAge(string cacheFile) =>
        DateTime.UtcNow - File.GetLastWriteTimeUtc(cacheFile);

    private static TimeSpan GetMaxAge(CacheRefreshInterval interval) => interval switch
    {
        CacheRefreshInterval.Daily   => TimeSpan.FromDays(1),
        CacheRefreshInterval.Weekly  => TimeSpan.FromDays(7),
        CacheRefreshInterval.Monthly => TimeSpan.FromDays(30),
        _                            => TimeSpan.MaxValue // Manual = never auto-refresh
    };

    // ── Content parser ────────────────────────────────────────────────────────

    private static QuoteSet? ParseContent(string url, string content)
    {
        // Name the set after the file in the URL, exactly as a local file would be.
        var path     = Uri.UnescapeDataString(new Uri(url).AbsolutePath);
        var fileName = Path.GetFileNameWithoutExtension(path);
        if (string.IsNullOrWhiteSpace(fileName)) fileName = "GitHub Quotes";

        var quotes = QuoteParser.Parse(content, GetQuoteExtension(url), fileName);
        if (quotes.Count == 0) return null;

        return new QuoteSet
        {
            Name       = fileName,
            SourcePath = url,
            Origin     = QuoteSetOrigin.GitHub,
            Quotes     = quotes,
            LoadedAt   = DateTime.UtcNow,
        };
    }

    // ── HttpClient factory ────────────────────────────────────────────────────

    private static HttpClient CreateHttpClient(HttpMessageHandler? handler)
    {
        var client = handler is null ? new HttpClient() : new HttpClient(handler);
        client.DefaultRequestHeaders.UserAgent.Add(
            new ProductInfoHeaderValue("QuoteScreensaver", "1.0"));
        client.Timeout = TimeSpan.FromSeconds(30);
        return client;
    }
}
