using System.Net;
using System.Net.Http.Headers;
using ProspectResearch.Core.Doffin;
using static ProspectResearch.Tests.Doffin.FakeDoffin; // lets the tests write Page(...) instead of FakeDoffin.Page(...)

namespace ProspectResearch.Tests.Doffin;

/// <summary>
/// Tests for DoffinClient with a pretend Doffin (FakeDoffin, no internet, no real key): it must send the key
/// in the right header, page until the last page, refuse a period with more than 1,000 notices before
/// paging, and wait when Doffin says "too many requests".
/// </summary>
public class DoffinClientTests
{
    private static DoffinClient ClientFor(FakeDoffin doffin)
    {
        return new DoffinClient(Key, new HttpClient(doffin), minimumGap: TimeSpan.Zero);
    }

    // xUnit's "stop" signal for the running test, so a hanging request can be cancelled.
    private static CancellationToken Cancel => TestContext.Current.CancellationToken;

    private static readonly DateOnly From = new(2026, 10, 1);
    private static readonly DateOnly To = new(2026, 10, 31);

    [Fact]
    public void SearchAddress_AsksForConstructionNotices_IssuedBetweenTheDays()
    {
        Assert.Equal(
            "https://api.doffin.no/public/v2/search?cpvCode=45000000&issueDateFrom=2026-10-01&issueDateTo=2026-10-31&numHitsPerPage=100&page=2",
            DoffinClient.SearchAddress(From, To, 2));
    }

    [Fact]
    public async Task Search_SendsTheKey_AndFetchesPagesUntilOneIsNotFull()
    {
        var doffin = new FakeDoffin(address => address.Query.Contains("page=1") ? Page(100, 130) : Page(30, 130, firstNumber: 101));

        var notices = await ClientFor(doffin).SearchConstructionNoticesAsync(From, To, Cancel);

        Assert.Equal(130, notices.Count);
        Assert.Equal(2, doffin.Requests.Count);
        Assert.All(doffin.KeysSent, key => Assert.Equal(Key, key));
        Assert.Equal(From, DayAskedFor(doffin.Requests[0], "issueDateFrom"));
    }

    [Fact]
    public async Task Search_MoreThan1000Notices_ThrowsBeforeReadingOn()
    {
        var doffin = new FakeDoffin(_ => Page(100, 1001));

        var error = await Assert.ThrowsAsync<DoffinTooManyHitsException>(() => ClientFor(doffin).SearchConstructionNoticesAsync(From, To, Cancel));

        Assert.Equal((From, To), (error.From, error.To));
        Assert.Single(doffin.Requests); // it stopped after the first page
    }

    [Fact]
    public async Task Search_TooManyRequests_WaitsAsAsked_ThenTriesAgain()
    {
        var first = true;
        var doffin = new FakeDoffin(_ =>
        {
            if (!first)
            {
                return Page(5, 5);
            }
            first = false;
            var busy = new HttpResponseMessage(HttpStatusCode.TooManyRequests);
            busy.Headers.RetryAfter = new RetryConditionHeaderValue(TimeSpan.Zero); // "wait 0 seconds", to keep the test fast
            return busy;
        });

        var notices = await ClientFor(doffin).SearchConstructionNoticesAsync(From, To, Cancel);

        Assert.Equal(5, notices.Count);
        Assert.Equal(2, doffin.Requests.Count);
    }

    [Fact]
    public async Task Search_WrongKey_ThrowsAtOnce_WithoutTheKeyInTheMessage()
    {
        var doffin = new FakeDoffin(_ => new HttpResponseMessage(HttpStatusCode.Unauthorized)
        {
            Content = new StringContent("""{"statusCode": 401, "message": "Access denied due to invalid subscription key."}"""),
        });

        var error = await Assert.ThrowsAsync<HttpRequestException>(() => ClientFor(doffin).SearchConstructionNoticesAsync(From, To, Cancel));

        Assert.Equal(HttpStatusCode.Unauthorized, error.StatusCode);
        Assert.Contains("Doffin answered 401", error.Message);
        Assert.DoesNotContain(Key, error.Message);
        Assert.Single(doffin.Requests); // a 401 isn't retried
    }

    [Fact]
    public void NewClient_WithoutAKey_IsRefused()
    {
        Assert.Throws<ArgumentException>(() => new DoffinClient("  "));
    }
}
