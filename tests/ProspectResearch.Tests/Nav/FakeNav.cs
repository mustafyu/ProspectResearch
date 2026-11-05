using System.Net;
using System.Text;

namespace ProspectResearch.Tests.Nav;

/// <summary>
/// A pretend NAV job feed for tests: it answers from memory, so tests never use the internet or a real token.
/// ": HttpMessageHandler" builds on the class that HttpClient sends every request through, so NavClient
/// can't tell the difference. By default it hands out a made-up public token, answers the feed with the
/// saved page (Fixtures/nav-feed-page.json) and each entry with its saved file (404 if there's none).
/// It writes down every address asked for, the token each request carried, and the feed's start time.
/// </summary>
internal class FakeNav : HttpMessageHandler
{
    /// <summary>The made-up public token FakeNav hands out.</summary>
    public const string PublicToken = "eyJmYWtl.eyJ0ZXN0.c2lnbmF0dXJl";

    // Optional: answers the feed pages instead of the fixture (the request's path → its answer).
    private readonly Func<string, HttpResponseMessage>? _feedAnswer;

    public FakeNav(Func<string, HttpResponseMessage>? feedAnswer = null)
    {
        _feedAnswer = feedAnswer;
    }

    /// <summary>Every path asked for, oldest first, e.g. "/api/v1/feedentry/6d76d298-...".</summary>
    public List<string> Requests { get; } = [];

    /// <summary>The token sent with each request (null if none), in the same order.</summary>
    public List<string?> TokensSent { get; } = [];

    /// <summary>The "If-Modified-Since" of each feed request.</summary>
    public List<DateTimeOffset?> FeedStarts { get; } = [];

    /// <summary>How many ad entries were fetched.</summary>
    public int EntriesFetched => Requests.Count(path => path.StartsWith("/api/v1/feedentry/"));

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var path = request.RequestUri!.AbsolutePath;
        Requests.Add(path);
        TokensSent.Add(request.Headers.Authorization?.Parameter);

        if (path == "/api/publicToken")
        {
            return Answer($"Current public token for Nav Job Vacancy Feed:\n{PublicToken}");
        }

        if (path.StartsWith("/api/v1/feedentry/"))
        {
            var file = FixturePath($"nav-entry-{path["/api/v1/feedentry/".Length..]}.json");
            return File.Exists(file) ? Answer(File.ReadAllText(file)) : Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound));
        }

        FeedStarts.Add(request.Headers.IfModifiedSince);
        return _feedAnswer != null
            ? Task.FromResult(_feedAnswer(path))
            : Answer(File.ReadAllText(FixturePath("nav-feed-page.json")));
    }

    /// <summary>Where the test project copies a fixture (see the .csproj).</summary>
    public static string FixturePath(string fileName) => Path.Combine(AppContext.BaseDirectory, "Nav", "Fixtures", fileName);

    /// <summary>A JSON answer, for tests that make their own feed pages.</summary>
    public static HttpResponseMessage Json(string json) => new(HttpStatusCode.OK) { Content = new StringContent(json, Encoding.UTF8, "application/json") };

    private static Task<HttpResponseMessage> Answer(string text) => Task.FromResult(Json(text));
}
