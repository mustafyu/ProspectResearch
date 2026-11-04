using System.Net;
using System.Text;
using System.Text.Json;
using ProspectResearch.Core.Ted;

namespace ProspectResearch.Tests.Ted;

/// <summary>
/// Tests for TedClient's paging and error handling, with a pretend TED that answers from memory
/// (no internet): it must ask for page after page until the last one, and stop at once on a refused query.
/// </summary>
public class TedClientTests
{
    // ---- Helpers ----

    // A pretend TED. ": HttpMessageHandler" builds on the class that HttpClient sends every request through,
    // so the client under test can't tell the difference. It writes down each request body it gets.
    private class FakeTed(Func<int, HttpResponseMessage> answerForRequest) : HttpMessageHandler
    {
        public List<string> RequestBodies { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            RequestBodies.Add(await request.Content!.ReadAsStringAsync(cancellationToken));
            return answerForRequest(RequestBodies.Count); // 1 for the first request, 2 for the second, ...
        }
    }

    // A page of "count" notices (only an ID each), out of "total" notices in the whole search.
    private static HttpResponseMessage Page(int count, int total, int firstNumber = 1)
    {
        var page = new
        {
            notices = Enumerable.Range(firstNumber, count).Select(i => new Dictionary<string, string> { ["publication-number"] = $"{i}-2026" }),
            totalNoticeCount = total,
        };
        return new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(JsonSerializer.Serialize(page), Encoding.UTF8, "application/json"),
        };
    }

    private static TedClient ClientFor(FakeTed ted)
    {
        return new TedClient(new HttpClient(ted), pauseBetweenPages: TimeSpan.Zero);
    }

    // xUnit's "stop" signal for the running test, so a hanging request can be cancelled.
    private static CancellationToken Cancel => TestContext.Current.CancellationToken;

    private static readonly DateOnly From = new(2026, 10, 1);
    private static readonly DateOnly To = new(2026, 10, 31);

    // ---- Tests ----

    [Fact]
    public void BuildQuery_AsksForNorwegianConstructionNotices_BetweenTheDates()
    {
        Assert.Equal(
            "buyer-country=NOR AND classification-cpv=45000000 AND publication-date>=20261001 AND publication-date<=20261031",
            TedClient.BuildQuery(From, To));
    }

    [Fact]
    public async Task Search_FetchesPagesUntilOneIsNotFull()
    {
        var ted = new FakeTed(request => request == 1 ? Page(100, 101) : Page(1, 101, firstNumber: 101));

        var notices = await ClientFor(ted).SearchConstructionNoticesAsync(From, To, Cancel);

        Assert.Equal(101, notices.Count);
        Assert.Equal("101-2026", notices[^1].PublicationNumber); // [^1] = the last one
        Assert.Equal(2, ted.RequestBodies.Count);
        // Read the bodies as JSON (the JSON writer escapes ">" as ">", so comparing raw text would fail).
        var first = JsonDocument.Parse(ted.RequestBodies[0]).RootElement;
        var second = JsonDocument.Parse(ted.RequestBodies[1]).RootElement;
        Assert.Equal(TedClient.BuildQuery(From, To), first.GetProperty("query").GetString());
        Assert.Equal(1, first.GetProperty("page").GetInt32());
        Assert.Equal(2, second.GetProperty("page").GetInt32());
    }

    [Fact]
    public async Task Search_StopsWhenEverythingIsCollected_EvenOnAFullPage()
    {
        var ted = new FakeTed(_ => Page(100, 100));

        var notices = await ClientFor(ted).SearchConstructionNoticesAsync(From, To, Cancel);

        Assert.Equal(100, notices.Count);
        Assert.Single(ted.RequestBodies); // no request for an empty page 2
    }

    [Fact]
    public async Task Search_ARefusedQuery_ThrowsAtOnce_WithTedsReason()
    {
        var ted = new FakeTed(_ => new HttpResponseMessage(HttpStatusCode.BadRequest)
        {
            Content = new StringContent("""{"message": "Unknown field: winner-nam"}"""),
        });

        var error = await Assert.ThrowsAsync<HttpRequestException>(() => ClientFor(ted).SearchConstructionNoticesAsync(From, To, Cancel));

        Assert.Equal(HttpStatusCode.BadRequest, error.StatusCode);
        Assert.Contains("Unknown field", error.Message);
        Assert.Single(ted.RequestBodies); // a 400 isn't retried: asking again wouldn't change it
    }

    [Fact]
    public async Task Search_EndBeforeStart_IsRefused()
    {
        var ted = new FakeTed(_ => Page(0, 0));

        await Assert.ThrowsAsync<ArgumentException>(() => ClientFor(ted).SearchConstructionNoticesAsync(To, From, Cancel));
        Assert.Empty(ted.RequestBodies);
    }
}
