using ProspectResearch.Core.Brreg;
using ProspectResearch.Core.Collector;
using ProspectResearch.Core.Events;
using ProspectResearch.Core.Models;
using ProspectResearch.Core.Nav;
using ProspectResearch.Core.Organisations;
using ProspectResearch.Tests.Brreg;
using ProspectResearch.Tests.Nav;
using static ProspectResearch.Tests.Collector.CollectorTestHelpers;

namespace ProspectResearch.Tests.Collector;

/// <summary>
/// Tests for NavCollector with a pretend NAV (the saved feed page: 1 closed ad, 1 ad from a software company,
/// 2 ads from the builder Sawi Bygg) and a pretend Brønnøysund: only the contractor's ads are kept, under its
/// company number, every ad is checked once, and a second run continues where the first got to.
/// </summary>
public class NavCollectorTests : IAsyncLifetime
{
    private const string Api = "/enhetsregisteret/api";

    private TestDatabase _db = null!;
    private EventStore _events = null!;
    private OrganisationStore _organisations = null!;
    private SeenJobAdStore _seen = null!;
    private FakeBrreg _brreg = null!;

    public async ValueTask InitializeAsync()
    {
        _db = await TestDatabase.CreateAsync();
        _events = new EventStore(_db.DatabasePath, Clock);
        _organisations = new OrganisationStore(_db.DatabasePath);
        _seen = new SeenJobAdStore(_db.DatabasePath, Clock);

        // NAV gives the branches' numbers (sub-units), so Brønnøysund answers through /underenheter.
        _brreg = new FakeBrreg()
            .Answer($"{Api}/underenheter/915819109", FakeBrreg.SubUnit("915819109", "SAWI BYGG AS", "915789870", "41.000", "3201", "BÆRUM"))
            .Answer($"{Api}/underenheter/918517987", FakeBrreg.SubUnit("918517987", "IGNITE AS", "818464142", "62.100", "0301", "OSLO"));
    }

    public async ValueTask DisposeAsync()
    {
        await _db.DisposeAsync();
    }

    private NavCollector CollectorFor(FakeNav nav)
    {
        return new NavCollector(new NavClient("token", new HttpClient(nav), TimeSpan.Zero),
            new BrregOrganisationClient(new HttpClient(_brreg)), _events, _organisations, _seen, Clock);
    }

    [Fact]
    public async Task Collect_KeepsOnlyTheContractorsAds_UnderItsCompanyNumber()
    {
        var nav = new FakeNav();

        var summary = await CollectorFor(nav).CollectAsync(cancellationToken: TestContext.Current.CancellationToken);

        Assert.Equal((3, 2), (summary.NoticesRead, summary.EventsAdded)); // 3 open ads checked, 2 kept
        Assert.Equal(1, summary.SkippedByType["not a contractor"]);
        var jobAds = await _events.ListPublishedSinceAsync(new DateOnly(2026, 10, 1));
        Assert.All(jobAds, e => Assert.Equal((EventType.JobAd, DataSources.Nav, "915789870"), (e.Type, e.Source, e.ContractorOrgNumber)));
        Assert.Equal(["Flislegger", "Snekker"], jobAds.Select(e => e.Title).Order());

        // The first run starts 3 weeks back; both employers are saved for next time.
        Assert.Equal(Clock.GetUtcNow() - NavCollector.Window, nav.FeedStarts.Single());
        Assert.Equal(2, (await _organisations.GetManyAsync(["915819109", "918517987"])).Count);
    }

    [Fact]
    public async Task ASecondRun_ChecksNoAdTwice_AndContinuesWhereTheFirstGotTo()
    {
        await CollectorFor(new FakeNav()).CollectAsync(cancellationToken: TestContext.Current.CancellationToken);
        var nav = new FakeNav();

        var second = await CollectorFor(nav).CollectAsync(cancellationToken: TestContext.Current.CancellationToken);

        Assert.Equal(0, nav.EntriesFetched);
        Assert.Equal(0, second.NoticesRead);
        // The feed starts an hour before the newest checked ad's change, not 3 weeks back again.
        // (To the second: the web header that carries the time has no milliseconds.)
        var newestChecked = new DateTimeOffset((await _seen.LatestFeedModifiedAtAsync())!.Value, TimeSpan.Zero);
        Assert.Equal(newestChecked.AddHours(-1), nav.FeedStarts.Single()!.Value, TimeSpan.FromSeconds(1));
    }

    [Fact]
    public async Task AFromScratchRun_FetchesEveryOpenAdAgain_SoOldAdsGetTheirOccupationCode()
    {
        await CollectorFor(new FakeNav()).CollectAsync(cancellationToken: TestContext.Current.CancellationToken);
        var nav = new FakeNav();
        var fromScratch = new NavCollector(new NavClient("token", new HttpClient(nav), TimeSpan.Zero),
            new BrregOrganisationClient(new HttpClient(_brreg)), _events, _organisations, _seen, Clock, fromScratch: true);

        var again = await fromScratch.CollectAsync(cancellationToken: TestContext.Current.CancellationToken);

        Assert.Equal(3, nav.EntriesFetched); // all 3 open ads, although they were checked before
        Assert.Equal(3, again.NoticesRead);
    }
}
