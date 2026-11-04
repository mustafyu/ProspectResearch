using ProspectResearch.Core.Collector;
using ProspectResearch.Core.Events;
using ProspectResearch.Core.Models;
using ProspectResearch.Core.Ted;
using ProspectResearch.Tests.Ted;

namespace ProspectResearch.Tests.Collector;

/// <summary>
/// Tests for TedCollector: where a run starts (24 months back the first time, a week before the newest saved
/// notice after that), how a period is split into months, and that a run saves the events and a second run
/// only updates them. TED is pretend (FakeTed answers with the saved fixture), the database is a test one.
/// </summary>
public class TedCollectorTests : IAsyncLifetime
{
    private TestDatabase _db = null!;
    private EventStore _store = null!;

    // "Today" in these tests: 4 November 2026, at noon Norwegian time (11:00 UTC).
    private static readonly DateOnly Today = new(2026, 11, 4);
    private static readonly TimeProvider Clock = new FixedClock(new DateTimeOffset(2026, 11, 4, 11, 0, 0, TimeSpan.Zero));

    public async ValueTask InitializeAsync()
    {
        _db = await TestDatabase.CreateAsync();
        _store = new EventStore(_db.DatabasePath, Clock);
    }

    public async ValueTask DisposeAsync()
    {
        await _db.DisposeAsync();
    }

    // ---- Helpers ----

    // A pretend clock that always says the same time.
    private class FixedClock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    private TedCollector CollectorFor(FakeTed ted)
    {
        return new TedCollector(new TedClient(new HttpClient(ted), pauseBetweenRequests: TimeSpan.Zero), _store, Clock);
    }

    // Saves one event as if an earlier run had found it.
    private Task SaveEarlierEvent(string source, DateOnly publishedOn)
    {
        return _store.SaveAsync(
        [
            new TriggerEvent { Source = source, SourceId = "earlier-1", Type = EventType.OpenTender, PublishedOn = publishedOn },
        ]);
    }

    // ---- Where a run starts ----

    [Fact]
    public async Task StartDate_FirstRun_GoesBack24Months()
    {
        var start = await CollectorFor(new FakeTed(_ => FakeTed.Page(0, 0))).StartDateAsync(Today);

        Assert.Equal(new DateOnly(2024, 11, 4), start);
    }

    [Fact]
    public async Task StartDate_LaterRun_StartsAWeekBeforeTheNewestSavedNotice()
    {
        await SaveEarlierEvent(DataSources.Ted, new DateOnly(2026, 11, 1));

        var start = await CollectorFor(new FakeTed(_ => FakeTed.Page(0, 0))).StartDateAsync(Today);

        Assert.Equal(new DateOnly(2026, 10, 25), start);
    }

    [Fact]
    public async Task StartDate_OnlyLooksAtTedsOwnEvents()
    {
        // A Doffin event from yesterday doesn't mean TED has been collected.
        await SaveEarlierEvent(DataSources.Doffin, new DateOnly(2026, 11, 3));

        var start = await CollectorFor(new FakeTed(_ => FakeTed.Page(0, 0))).StartDateAsync(Today);

        Assert.Equal(new DateOnly(2024, 11, 4), start);
    }

    // ---- Months ----

    [Fact]
    public void MonthWindows_SplitsIntoMonths_OldestFirst_EndingOnTheLastDay()
    {
        var windows = TedCollector.MonthWindows(new DateOnly(2026, 1, 15), new DateOnly(2026, 3, 3));

        Assert.Equal(
            [(new DateOnly(2026, 1, 15), new DateOnly(2026, 2, 14)), (new DateOnly(2026, 2, 15), new DateOnly(2026, 3, 3))],
            windows);
    }

    [Fact]
    public void MonthWindows_24Months_Gives25Pieces_WithNoGapsOrOverlaps()
    {
        var windows = TedCollector.MonthWindows(new DateOnly(2024, 11, 4), Today);

        Assert.Equal(25, windows.Count); // 24 whole months, plus 4 November 2026 itself
        for (var i = 1; i < windows.Count; i++)
        {
            Assert.Equal(windows[i - 1].To.AddDays(1), windows[i].From);
        }
        Assert.Equal(Today, windows[^1].To);
    }

    // ---- A whole run ----

    [Fact]
    public async Task Collect_SavesTheEvents_AndASecondRunOnlyUpdatesThem()
    {
        // A run a week ago saved one notice from 1 November, so this run reads 25 Oct – 4 Nov: one month.
        await SaveEarlierEvent(DataSources.Ted, new DateOnly(2026, 11, 1));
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
    }

    // Collects progress lines in a list.
    private class ListProgress(List<string> lines) : IProgress<string>
    {
        public void Report(string value) => lines.Add(value);
    }
}
