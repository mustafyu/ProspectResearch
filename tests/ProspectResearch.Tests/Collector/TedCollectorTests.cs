using ProspectResearch.Core.Collector;
using ProspectResearch.Core.Events;
using ProspectResearch.Core.Models;
using ProspectResearch.Core.Ted;
using ProspectResearch.Tests.Ted;
using static ProspectResearch.Tests.Collector.CollectorTestHelpers;

namespace ProspectResearch.Tests.Collector;

/// <summary>
/// Tests for TedCollector: a run saves the events, a second run only updates them, and every award's full
/// file is fetched for its real winners. TED is pretend (FakeTed answers with the saved fixtures), the
/// database is a test one. Which days a run reads is tested in CollectionPlanTests.
/// </summary>
public class TedCollectorTests : IAsyncLifetime
{
    private TestDatabase _db = null!;
    private EventStore _store = null!;

    public async ValueTask InitializeAsync()
    {
        _db = await TestDatabase.CreateAsync();
        _store = new EventStore(_db.DatabasePath, Clock);
    }

    public async ValueTask DisposeAsync()
    {
        await _db.DisposeAsync();
    }

    private TedCollector CollectorFor(FakeTed ted)
    {
        return new TedCollector(new TedClient(new HttpClient(ted), pauseBetweenRequests: TimeSpan.Zero), _store, Clock);
    }

    [Fact]
    public async Task Collect_SavesTheEvents_AndASecondRunOnlyUpdatesThem()
    {
        // A run a week ago saved one notice from 1 November, so this run reads 25 Oct – 4 Nov: one month.
        await _store.SaveAsync(
        [
            new TriggerEvent { Source = DataSources.Ted, SourceId = "earlier-1", Type = EventType.OpenTender, PublishedOn = new DateOnly(2026, 11, 1) },
        ]);
        var ted = new FakeTed(_ => FakeTed.FixturePage(), FakeTed.FixtureFile);
        var lines = new List<string>();

        var first = await CollectorFor(ted).CollectAsync(new ListProgress(lines), TestContext.Current.CancellationToken);
        var second = await CollectorFor(ted).CollectAsync(cancellationToken: TestContext.Current.CancellationToken);

        // The fixture: 9 notices, 1 early notice skipped, 4 tenders, 4 awards. Two awards have their file
        // saved (2 winners + 1 winner); the other two get a 404 and keep their 1 named winner each. 9 events.
        Assert.Equal((new DateOnly(2026, 10, 25), Today), (first.From, first.To));
        Assert.Equal((9, 9, 0), (first.NoticesRead, first.EventsAdded, first.EventsUpdated));
        Assert.Equal(1, first.SkippedByType["pin-only"]);
        Assert.Equal(2, first.AwardsWithoutFile);
        Assert.Single(lines); // one line per month
        Assert.Equal((0, 9), (second.EventsAdded, second.EventsUpdated));
    }

    [Fact]
    public async Task Collect_FetchesTheFullFileOfEveryAward_AndUsesItsWinners()
    {
        var ted = new FakeTed(_ => FakeTed.FixturePage(), FakeTed.FixtureFile);

        await CollectorFor(ted).CollectAsync(cancellationToken: TestContext.Current.CancellationToken);

        // Only the 4 awards, once each (per run), not the tenders.
        Assert.Equal(["714650-2026", "718780-2026", "725241-2026", "733370-2026"], ted.FilesAskedFor.Distinct().Order());
        Assert.Equal(4 * 25, ted.FilesAskedFor.Count); // the first run reads 25 months, each answered with the fixture

        // 725241: the search lists both bidders' org numbers; the file says only BMO Entreprenør won.
        var bmo = Assert.Single(await _store.ListPublishedSinceAsync(new DateOnly(2026, 1, 1)), e => e.SourceId == "725241-2026");
        Assert.Equal(("976098412", "BMO Entreprenør AS"), (bmo.ContractorOrgNumber, bmo.ContractorName));

        // Both bidders are saved too, and only BMO is marked as the winner.
        var bidders = await _store.ListBiddersAsync(DataSources.Ted, "725241-2026");
        Assert.Equal(
            [("BMO Entreprenør AS", true), ("Consolvo AS", false)],
            bidders.Select(b => (b.Name, b.Won)).OrderBy(b => b.Name));
    }
}
