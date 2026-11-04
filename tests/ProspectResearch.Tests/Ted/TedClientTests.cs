using System.Net;
using System.Text.Json;
using ProspectResearch.Core.Ted;
using static ProspectResearch.Tests.Ted.FakeTed; // lets the tests write Page(...) instead of FakeTed.Page(...)

namespace ProspectResearch.Tests.Ted;

/// <summary>
/// Tests for TedClient's paging and error handling, with a pretend TED that answers from memory
/// (FakeTed, no internet): it must ask for page after page until the last one, and stop at once on a refused query.
/// </summary>
public class TedClientTests
{
    // ---- Helpers ----

    private static TedClient ClientFor(FakeTed ted)
    {
        return new TedClient(new HttpClient(ted), pauseBetweenRequests: TimeSpan.Zero);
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
        // Read the bodies as JSON (the JSON writer turns ">" into an escape code, so comparing raw text would fail).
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

    [Fact]
    public async Task GetNoticeXml_FetchesTheNoticesFullFile()
    {
        var ted = new FakeTed(_ => Page(0, 0), FixtureFile);

        var xml = await ClientFor(ted).GetNoticeXmlAsync("725241-2026", Cancel);

        Assert.Equal(["725241-2026"], ted.FilesAskedFor);
        Assert.Contains("BMO Entreprenør AS", xml);
    }

    [Fact]
    public async Task GetNoticeXml_AMissingFile_ThrowsAtOnce()
    {
        var ted = new FakeTed(_ => Page(0, 0)); // answers 404 for every file

        var error = await Assert.ThrowsAsync<HttpRequestException>(() => ClientFor(ted).GetNoticeXmlAsync("1-2026", Cancel));

        Assert.Equal(HttpStatusCode.NotFound, error.StatusCode);
        Assert.Single(ted.FilesAskedFor); // a 404 isn't retried
    }
}
