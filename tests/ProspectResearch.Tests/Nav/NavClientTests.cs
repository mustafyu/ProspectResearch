using ProspectResearch.Core.Nav;

namespace ProspectResearch.Tests.Nav;

/// <summary>
/// Tests for NavClient with a pretend NAV (FakeNav, no internet): it uses our own token if there is one and
/// NAV's public token otherwise, starts the feed at the given time, follows the pages to the end, and reads
/// an ad's entry.
/// </summary>
public class NavClientTests
{
    private static readonly DateTimeOffset Since = new(2026, 10, 29, 0, 0, 0, TimeSpan.Zero);

    private static CancellationToken Cancel => TestContext.Current.CancellationToken;

    [Fact]
    public async Task WithoutOwnToken_FetchesThePublicToken_AndSendsIt()
    {
        var nav = new FakeNav();
        var client = new NavClient(null, new HttpClient(nav), TimeSpan.Zero);

        await client.ReadFeedAsync(Since, Cancel);

        Assert.True(client.UsesPublicToken);
        Assert.Equal(["/api/publicToken", "/api/v1/feed"], nav.Requests);
        Assert.Equal(FakeNav.PublicToken, nav.TokensSent[1]);
        Assert.Equal(Since, nav.FeedStarts.Single()); // "If-Modified-Since": where the feed starts
    }

    [Fact]
    public async Task WithOwnToken_NeverAsksForThePublicOne()
    {
        var nav = new FakeNav();

        await new NavClient("our-own-token", new HttpClient(nav), TimeSpan.Zero).ReadFeedAsync(Since, Cancel);

        Assert.Equal(["/api/v1/feed"], nav.Requests);
        Assert.Equal("our-own-token", nav.TokensSent.Single());
    }

    [Fact]
    public async Task ReadFeed_FollowsTheNextPages_UntilAPageIsEmpty()
    {
        var nav = new FakeNav(path => path switch
        {
            "/api/v1/feed" => FakeNav.Json("""{"next_url": "/api/v1/feed/page-2", "items": [{"id": "a", "url": "/api/v1/feedentry/a"}]}"""),
            "/api/v1/feed/page-2" => FakeNav.Json("""{"next_url": "/api/v1/feed/page-3", "items": [{"id": "b", "url": "/api/v1/feedentry/b"}]}"""),
            _ => FakeNav.Json("""{"next_url": "/api/v1/feed/page-3", "items": []}"""),
        });

        var items = await new NavClient("token", new HttpClient(nav), TimeSpan.Zero).ReadFeedAsync(Since, Cancel);

        Assert.Equal(["a", "b"], items.Select(i => i.Id));
        Assert.Equal(3, nav.FeedStarts.Count); // three pages read, the last one empty
    }

    [Fact]
    public async Task GetEntry_ReadsTheAdsEmployerAndPlace()
    {
        var nav = new FakeNav();

        var entry = await new NavClient("token", new HttpClient(nav), TimeSpan.Zero)
            .GetEntryAsync("/api/v1/feedentry/6d76d298-d567-4662-a7a2-4a0d9db4c86f", Cancel);

        Assert.Equal("ACTIVE", entry!.Status);
        Assert.Equal(("Sawi Bygg As", "915819109"), (entry.Content!.Employer!.Name, entry.Content.Employer.OrgNumber));
        Assert.Equal("AKERSHUS", entry.Content.WorkLocations![0].County);
    }
}
