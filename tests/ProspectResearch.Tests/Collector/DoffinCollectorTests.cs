using ProspectResearch.Core.Collector;
using ProspectResearch.Core.Doffin;
using ProspectResearch.Core.Events;
using ProspectResearch.Core.Models;
using ProspectResearch.Tests.Doffin;
using static ProspectResearch.Tests.Collector.CollectorTestHelpers;

namespace ProspectResearch.Tests.Collector;

/// <summary>
/// Tests for DoffinCollector: a run saves the events, a second run only updates them, and a month with more
/// notices than one Doffin query can read is split in halves instead of being skipped. Doffin is pretend
/// (FakeDoffin, no internet, no real key), the database is a test one.
/// </summary>
public class DoffinCollectorTests : IAsyncLifetime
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

    private DoffinCollector CollectorFor(FakeDoffin doffin)
    {
        var client = new DoffinClient(FakeDoffin.Key, new HttpClient(doffin), minimumGap: TimeSpan.Zero);
        return new DoffinCollector(client, _store, Clock);
    }

    // As if an earlier run had saved a Doffin notice from 1 November: this run reads 25 Oct – 4 Nov, one month.
    private Task SaveEarlierDoffinEvent()
    {
        return _store.SaveAsync(
        [
            new TriggerEvent { Source = DataSources.Doffin, SourceId = "earlier-1", Type = EventType.OpenTender, PublishedOn = new DateOnly(2026, 11, 1) },
        ]);
    }

    [Fact]
    public async Task Collect_SavesTheEvents_AndASecondRunOnlyUpdatesThem()
    {
        await SaveEarlierDoffinEvent();
        var doffin = new FakeDoffin(_ => FakeDoffin.FixturePage());
        var lines = new List<string>();

        var first = await CollectorFor(doffin).CollectAsync(new ListProgress(lines), TestContext.Current.CancellationToken);
        var second = await CollectorFor(doffin).CollectAsync(cancellationToken: TestContext.Current.CancellationToken);

        // The fixture: 7 notices, 6 events (3 tenders, awards with 1 + 2 companies), an advisory and a
        // cancelled notice skipped.
        Assert.Equal((new DateOnly(2026, 10, 25), Today), (first.From, first.To));
        Assert.Equal((7, 6, 0), (first.NoticesRead, first.EventsAdded, first.EventsUpdated));
        Assert.Equal(1, first.SkippedByType["ADVISORY_NOTICE"]);
        Assert.Equal(1, first.SkippedByType["CANCELLED_OR_MISSING_CONCLUSION_OF_CONTRACT"]);
        Assert.Single(lines); // one line per month
        Assert.Equal((0, 6), (second.EventsAdded, second.EventsUpdated));
    }

    [Fact]
    public async Task Collect_AMonthWithTooManyNotices_IsSplitInHalves()
    {
        await SaveEarlierDoffinEvent();

        // The whole period (25 Oct – 4 Nov, 11 days) has "1,200" notices; each half has fewer than 1,000.
        var doffin = new FakeDoffin(address =>
        {
            var days = FakeDoffin.DayAskedFor(address, "issueDateTo").DayNumber - FakeDoffin.DayAskedFor(address, "issueDateFrom").DayNumber + 1;
            return days == 11 ? FakeDoffin.Page(100, 1200) : FakeDoffin.Page(3, 3, firstNumber: days * 10);
        });

        var summary = await CollectorFor(doffin).CollectAsync(cancellationToken: TestContext.Current.CancellationToken);

        Assert.Equal(1, summary.WindowsSplit);
        Assert.Equal(3, doffin.Requests.Count);  // the whole period (refused), then each half
        Assert.Equal(6, summary.NoticesRead);    // 3 from each half
        Assert.Equal(
            [(new DateOnly(2026, 10, 25), new DateOnly(2026, 10, 30)), (new DateOnly(2026, 10, 31), new DateOnly(2026, 11, 4))],
            doffin.Requests.Skip(1).Select(r => (FakeDoffin.DayAskedFor(r, "issueDateFrom"), FakeDoffin.DayAskedFor(r, "issueDateTo"))));
    }
}
