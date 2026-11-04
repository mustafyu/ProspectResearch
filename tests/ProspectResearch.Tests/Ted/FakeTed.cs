using System.Net;
using System.Text;
using System.Text.Json;

namespace ProspectResearch.Tests.Ted;

/// <summary>
/// A pretend TED for tests: it answers from memory, so tests never use the internet.
/// ": HttpMessageHandler" builds on the class that HttpClient sends every request through, so the
/// TedClient under test can't tell the difference: new TedClient(new HttpClient(fakeTed), TimeSpan.Zero).
/// Searches (POST) are answered by "searchAnswer", notice files (GET .../notice/{id}/xml) by "fileAnswer"
/// (default: 404 Not Found). It writes down every request, so tests can check what was asked.
/// </summary>
internal class FakeTed(Func<int, HttpResponseMessage> searchAnswer, Func<string, HttpResponseMessage>? fileAnswer = null)
    : HttpMessageHandler
{
    /// <summary>The JSON body of every search request so far, oldest first.</summary>
    public List<string> RequestBodies { get; } = [];

    /// <summary>The publication number of every notice file asked for, oldest first.</summary>
    public List<string> FilesAskedFor { get; } = [];

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        if (request.Method == HttpMethod.Get)
        {
            // ".../notice/714650-2026/xml": the publication number is the second-to-last part of the address.
            var publicationNumber = request.RequestUri!.Segments[^2].TrimEnd('/');
            FilesAskedFor.Add(publicationNumber);
            return fileAnswer?.Invoke(publicationNumber) ?? new HttpResponseMessage(HttpStatusCode.NotFound);
        }

        RequestBodies.Add(await request.Content!.ReadAsStringAsync(cancellationToken));
        return searchAnswer(RequestBodies.Count); // 1 for the first search request, 2 for the second, ...
    }

    /// <summary>A page of "count" made-up notices (only an ID each), out of "total" in the whole search.</summary>
    public static HttpResponseMessage Page(int count, int total, int firstNumber = 1)
    {
        var page = new
        {
            notices = Enumerable.Range(firstNumber, count).Select(i => new Dictionary<string, string> { ["publication-number"] = $"{i}-2026" }),
            totalNoticeCount = total,
        };
        return Answer(JsonSerializer.Serialize(page), "application/json");
    }

    /// <summary>The saved real TED search answer in Fixtures/ted-search-page.json (9 notices, one page).</summary>
    public static HttpResponseMessage FixturePage()
    {
        return Answer(File.ReadAllText(FixturePath("ted-search-page.json")), "application/json");
    }

    /// <summary>
    /// The saved full file of a notice, Fixtures/ted-notice-{number}.xml, or 404 if we haven't saved it.
    /// Saved: 725241-2026 (2 bidders, 1 winner) and 714650-2026 (2 winners). Contact persons are removed.
    /// </summary>
    public static HttpResponseMessage FixtureFile(string publicationNumber)
    {
        var path = FixturePath($"ted-notice-{publicationNumber}.xml");
        return File.Exists(path)
            ? Answer(File.ReadAllText(path), "application/xml")
            : new HttpResponseMessage(HttpStatusCode.NotFound);
    }

    /// <summary>Where the test project copies a fixture (see the .csproj).</summary>
    public static string FixturePath(string fileName) => Path.Combine(AppContext.BaseDirectory, "Ted", "Fixtures", fileName);

    private static HttpResponseMessage Answer(string text, string mediaType)
    {
        return new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(text, Encoding.UTF8, mediaType),
        };
    }
}
