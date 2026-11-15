using System.Net;
using System.Net.Http.Headers;
using QuoteScreensaver.Models;
using QuoteScreensaver.Services;

namespace QuoteScreensaver.Tests;

public class GitHubUrlTests
{
    [Theory]
    [InlineData("https://github.com/user/repo/blob/main/quotes/file.txt",
                "https://raw.githubusercontent.com/user/repo/main/quotes/file.txt")]
    [InlineData("https://github.com/user/repo/tree/main/quotes/",
                "https://api.github.com/repos/user/repo/contents/quotes?ref=main")]
    [InlineData("https://github.com/user/repo/tree/main",
                "https://api.github.com/repos/user/repo/contents?ref=main")]
    [InlineData("https://github.com/user/repo",
                "https://api.github.com/repos/user/repo/contents")]
    [InlineData("  https://raw.githubusercontent.com/user/repo/main/q.csv  ",
                "https://raw.githubusercontent.com/user/repo/main/q.csv")]
    [InlineData("https://example.com/github.com/blob/quotes.txt",
                "https://example.com/github.com/blob/quotes.txt")]
    public void Normalises(string input, string expected) =>
        Assert.Equal(expected, GitHubQuoteLoader.NormaliseUrl(input));

    [Theory]
    [InlineData("not a url")]
    [InlineData("ftp://github.com/user/repo")]
    [InlineData("C:\\quotes\\file.txt")]
    public void Rejects_non_http_urls(string input) =>
        Assert.Throws<FormatException>(() => GitHubQuoteLoader.NormaliseUrl(input));

    [Fact]
    public void Folder_detection()
    {
        Assert.True(GitHubQuoteLoader.IsFolderUrl("https://api.github.com/repos/u/r/contents/quotes?ref=main"));
        Assert.False(GitHubQuoteLoader.IsFolderUrl("https://raw.githubusercontent.com/u/r/main/contents/q.csv"));
    }

    [Fact]
    public void Directory_listing_keeps_files_only()
    {
        var files = GitHubQuoteLoader.ParseDirectoryListing(
            """
            [ {"type":"file","name":"a.csv","download_url":"https://x/a.csv"},
              {"type":"dir","name":"sub","download_url":null},
              {"type":"file","name":"b.txt","download_url":"https://x/b.txt"} ]
            """);
        Assert.Equal(new[] { "a.csv", "b.txt" }, files.Select(f => f.Name));
        Assert.Empty(GitHubQuoteLoader.ParseDirectoryListing("{\"message\":\"rate limited\"}"));
        Assert.Empty(GitHubQuoteLoader.ParseDirectoryListing("not json"));
    }
}

public class GitHubQuoteLoaderTests : IDisposable
{
    private const string RawUrl    = "https://raw.githubusercontent.com/user/repo/main/quotes/saints.csv";
    private const string BlobUrl   = "https://github.com/user/repo/blob/main/quotes/saints.csv";
    private const string TreeUrl   = "https://github.com/user/repo/tree/main/quotes";
    private const string ApiUrl    = "https://api.github.com/repos/user/repo/contents/quotes?ref=main";
    private const string SaintsCsv = "Quote,Author\n\"Pray, hope, and don't worry.\",St. Padre Pio\n\"My vocation is love.\",St. Thérèse\n";

    private readonly string _cache = Path.Combine(Path.GetTempPath(), "qs-cache-" + Guid.NewGuid().ToString("N"));
    private readonly FakeHandler _http = new();

    public void Dispose()
    {
        try { Directory.Delete(_cache, recursive: true); } catch { }
    }

    private GitHubQuoteLoader NewLoader() => new(_cache, _http);

    /// <summary>Makes every cached file look older than any refresh interval.</summary>
    private void AgeCache()
    {
        foreach (var f in Directory.EnumerateFiles(_cache))
            File.SetLastWriteTimeUtc(f, DateTime.UtcNow.AddDays(-90));
    }

    [Fact]
    public async Task Downloads_and_names_the_set_after_the_file()
    {
        _http.Respond(RawUrl, SaintsCsv);

        var set = Assert.Single(await NewLoader().LoadAsync(RawUrl));

        Assert.Equal("saints", set.Name);
        Assert.Equal(QuoteSetOrigin.GitHub, set.Origin);
        Assert.Equal(2, set.Quotes.Count);
        Assert.Equal("GitHub:saints", set.Id);
    }

    [Fact]
    public async Task Fresh_cache_is_used_without_network_and_keeps_name_and_origin()
    {
        _http.Respond(RawUrl, SaintsCsv);
        await NewLoader().LoadAsync(RawUrl);
        Assert.Equal(1, _http.Count(RawUrl));

        var set = Assert.Single(await NewLoader().LoadAsync(RawUrl));

        Assert.Equal(1, _http.Count(RawUrl));            // no second request
        Assert.Equal("saints", set.Name);                 // not the cache file's hash
        Assert.Equal(QuoteSetOrigin.GitHub, set.Origin);  // not "Local"
        Assert.Equal(2, set.Quotes.Count);
    }

    [Fact]
    public async Task Stale_cache_is_used_when_offline_even_for_a_blob_url()
    {
        _http.Respond(RawUrl, SaintsCsv);
        await NewLoader().LoadAsync(BlobUrl);
        AgeCache();
        _http.GoOffline();

        var set = Assert.Single(await NewLoader().LoadAsync(BlobUrl));

        Assert.Equal("saints", set.Name);
        Assert.Equal(2, set.Quotes.Count);
    }

    [Fact]
    public async Task Offline_with_no_cache_returns_nothing_and_does_not_throw()
    {
        _http.GoOffline();
        Assert.Empty(await NewLoader().LoadAsync(RawUrl));
        Assert.Empty(await NewLoader().LoadAsync(TreeUrl));
        Assert.Empty(await NewLoader().LoadAsync("not a url"));
        Assert.Empty(await NewLoader().LoadAsync(""));
    }

    [Fact]
    public async Task Stale_cache_is_revalidated_with_its_etag()
    {
        _http.Respond(RawUrl, SaintsCsv, etag: "\"v1\"");
        await NewLoader().LoadAsync(RawUrl);
        AgeCache();

        var set = Assert.Single(await NewLoader().LoadAsync(RawUrl));

        Assert.Equal(2, _http.Count(RawUrl));
        Assert.Equal("\"v1\"", _http.LastIfNoneMatch(RawUrl));
        Assert.Equal(HttpStatusCode.NotModified, _http.LastStatus(RawUrl));
        Assert.Equal(2, set.Quotes.Count);

        // The 304 restarted the freshness clock: the next load needs no network.
        await NewLoader().LoadAsync(RawUrl);
        Assert.Equal(2, _http.Count(RawUrl));
    }

    [Fact]
    public async Task Changed_file_replaces_the_cached_copy()
    {
        _http.Respond(RawUrl, SaintsCsv, etag: "\"v1\"");
        await NewLoader().LoadAsync(RawUrl);
        AgeCache();
        _http.Respond(RawUrl, "Quote,Author\nOnly one now,Someone\n", etag: "\"v2\"");

        var set = Assert.Single(await NewLoader().LoadAsync(RawUrl));
        Assert.Single(set.Quotes);

        _http.GoOffline();
        AgeCache();
        set = Assert.Single(await NewLoader().LoadAsync(RawUrl));
        Assert.Equal("Only one now", Assert.Single(set.Quotes).Text);
    }

    [Fact]
    public async Task Force_refresh_ignores_a_fresh_cache()
    {
        _http.Respond(RawUrl, SaintsCsv);
        await NewLoader().LoadAsync(RawUrl);
        await NewLoader().LoadAsync(RawUrl, forceRefresh: true);
        Assert.Equal(2, _http.Count(RawUrl));
    }

    [Fact]
    public async Task Folder_loads_every_quote_file_in_listing_order()
    {
        RespondWithFolder();

        var sets = await NewLoader().LoadAsync(TreeUrl);

        Assert.Equal(new[] { "alpha", "beta", "gamma" }, sets.Select(s => s.Name));
        Assert.Equal(0, _http.Count("https://dl/readme.md"));
        Assert.All(sets, s => Assert.Equal(QuoteSetOrigin.GitHub, s.Origin));
    }

    [Fact]
    public async Task Folder_falls_back_to_cache_when_offline()
    {
        RespondWithFolder();
        await NewLoader().LoadAsync(TreeUrl);
        AgeCache();
        _http.GoOffline();

        var sets = await NewLoader().LoadAsync(TreeUrl);

        Assert.Equal(new[] { "alpha", "beta", "gamma" }, sets.Select(s => s.Name));
    }

    [Fact]
    public async Task One_broken_file_does_not_lose_the_rest_of_the_folder()
    {
        RespondWithFolder();
        _http.Fail("https://dl/beta.txt", HttpStatusCode.InternalServerError);

        var sets = await NewLoader().LoadAsync(TreeUrl);

        Assert.Equal(new[] { "alpha", "gamma" }, sets.Select(s => s.Name));
    }

    private void RespondWithFolder()
    {
        _http.Respond(ApiUrl,
            """
            [ {"type":"file","name":"alpha.csv","download_url":"https://dl/alpha.csv"},
              {"type":"file","name":"beta.txt","download_url":"https://dl/beta.txt"},
              {"type":"file","name":"readme.md","download_url":"https://dl/readme.md"},
              {"type":"dir","name":"more","download_url":null},
              {"type":"file","name":"gamma.csv","download_url":"https://dl/gamma.csv"} ]
            """);
        _http.Respond("https://dl/alpha.csv", "Quote,Author\nAlpha quote,A\n");
        _http.Respond("https://dl/beta.txt", "Beta quote -- B\n");
        _http.Respond("https://dl/gamma.csv", "Gamma quote,C\n");
    }
}

/// <summary>In-memory stand-in for the network, with ETag / 304 behaviour like GitHub's.</summary>
internal sealed class FakeHandler : HttpMessageHandler
{
    private readonly object _gate = new();
    private readonly Dictionary<string, (string Body, string? ETag, HttpStatusCode Status)> _routes = new();
    private readonly List<(string Url, string? IfNoneMatch, HttpStatusCode Status)> _log = new();
    private bool _offline;

    public void Respond(string url, string body, string? etag = null)
    {
        lock (_gate) _routes[url] = (body, etag, HttpStatusCode.OK);
    }

    public void Fail(string url, HttpStatusCode status)
    {
        lock (_gate) _routes[url] = ("", null, status);
    }

    public void GoOffline() { lock (_gate) _offline = true; }

    public int Count(string url) { lock (_gate) return _log.Count(e => e.Url == url); }
    public string? LastIfNoneMatch(string url) { lock (_gate) return _log.Last(e => e.Url == url).IfNoneMatch; }
    public HttpStatusCode LastStatus(string url) { lock (_gate) return _log.Last(e => e.Url == url).Status; }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        var url = request.RequestUri!.ToString();
        var ifNoneMatch = request.Headers.TryGetValues("If-None-Match", out var v) ? v.FirstOrDefault() : null;

        lock (_gate)
        {
            if (_offline) throw new HttpRequestException("No such host is known.");

            HttpResponseMessage response;
            if (!_routes.TryGetValue(url, out var route))
                response = new HttpResponseMessage(HttpStatusCode.NotFound);
            else if (route.Status != HttpStatusCode.OK)
                response = new HttpResponseMessage(route.Status);
            else if (route.ETag is not null && route.ETag == ifNoneMatch)
                response = new HttpResponseMessage(HttpStatusCode.NotModified);
            else
            {
                response = new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(route.Body) };
                if (route.ETag is not null) response.Headers.ETag = EntityTagHeaderValue.Parse(route.ETag);
            }

            _log.Add((url, ifNoneMatch, response.StatusCode));
            return Task.FromResult(response);
        }
    }
}
