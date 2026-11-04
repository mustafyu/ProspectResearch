using System.Net;
using System.Text;
using System.Text.Json;

namespace ProspectResearch.Tests.Doffin;

/// <summary>
/// A pretend Doffin for tests: it answers from memory, so tests never use the internet or a real key.
/// ": HttpMessageHandler" builds on the class that HttpClient sends every request through, so the
/// DoffinClient under test can't tell the difference:
///   new DoffinClient(FakeDoffin.Key, new HttpClient(fakeDoffin), minimumGap: TimeSpan.Zero).
/// It writes down every address asked for, and the key header each request carried.
/// </summary>
internal class FakeDoffin(Func<Uri, HttpResponseMessage> answer) : HttpMessageHandler
{
    /// <summary>A made-up key for tests.</summary>
    public const string Key = "test-key-not-real";

    /// <summary>Every address asked for, oldest first.</summary>
    public List<Uri> Requests { get; } = [];

    /// <summary>The value of the key header on each request (null if it was missing).</summary>
    public List<string?> KeysSent { get; } = [];

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        Requests.Add(request.RequestUri!);
        KeysSent.Add(request.Headers.TryGetValues("Ocp-Apim-Subscription-Key", out var keys) ? keys.Single() : null);
        return Task.FromResult(answer(request.RequestUri!));
    }

    /// <summary>A page of "count" made-up tenders (only an ID and a type each), out of "total" in the whole search.</summary>
    public static HttpResponseMessage Page(int count, int total, int firstNumber = 1)
    {
        var page = new
        {
            numHitsTotal = total,
            hits = Enumerable.Range(firstNumber, count).Select(i => new { id = $"2026-{i}", type = "ANNOUNCEMENT_OF_COMPETITION" }),
        };
        return Answer(JsonSerializer.Serialize(page));
    }

    /// <summary>
    /// The saved real Doffin answer in Fixtures/doffin-search-page.json: 7 notices from the phase 1 test
    /// (2025-11 – 2025-12), one per case. Long texts and CPV code lists are shortened.
    /// </summary>
    public static HttpResponseMessage FixturePage()
    {
        return Answer(File.ReadAllText(FixturePath));
    }

    /// <summary>Where the test project copies the fixture (see the .csproj).</summary>
    public static string FixturePath => Path.Combine(AppContext.BaseDirectory, "Doffin", "Fixtures", "doffin-search-page.json");

    /// <summary>The "issueDateFrom" or "issueDateTo" day asked for in a request address.</summary>
    public static DateOnly DayAskedFor(Uri address, string parameter)
    {
        // The query looks like "?cpvCode=45000000&issueDateFrom=2026-10-01&...": find "parameter=" and read the day.
        var part = address.Query.TrimStart('?').Split('&').Single(p => p.StartsWith(parameter + "="));
        return DateOnly.ParseExact(part[(parameter.Length + 1)..], "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
    }

    private static HttpResponseMessage Answer(string json)
    {
        return new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json"),
        };
    }
}
