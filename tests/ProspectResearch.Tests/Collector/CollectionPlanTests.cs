using ProspectResearch.Core.Collector;
using ProspectResearch.Core.Events;
using ProspectResearch.Core.Models;
using static ProspectResearch.Tests.Collector.CollectorTestHelpers;

namespace ProspectResearch.Tests.Collector;

/// <summary>
/// Tests for CollectionPlan: where a run starts (24 months back the first time, a week before the newest
/// saved notice of the same source after that), how a period is split into months, and "today" in Norway.
/// </summary>
public class CollectionPlanTests : IAsyncLifetime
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
        Assert.Equal(new DateOnly(2024, 11, 4), await CollectionPlan.StartDateAsync(_store, DataSources.Ted, Today));
    }

    [Fact]
    public async Task StartDate_LaterRun_StartsAWeekBeforeTheNewestSavedNotice()
    {
        await SaveEarlierEvent(DataSources.Ted, new DateOnly(2026, 11, 1));

        Assert.Equal(new DateOnly(2026, 10, 25), await CollectionPlan.StartDateAsync(_store, DataSources.Ted, Today));
    }

    [Fact]
    public async Task StartDate_OnlyLooksAtTheSourcesOwnEvents()
    {
        // A Doffin event from yesterday doesn't mean TED has been collected.
        await SaveEarlierEvent(DataSources.Doffin, new DateOnly(2026, 11, 3));

        Assert.Equal(new DateOnly(2024, 11, 4), await CollectionPlan.StartDateAsync(_store, DataSources.Ted, Today));
        Assert.Equal(new DateOnly(2026, 10, 27), await CollectionPlan.StartDateAsync(_store, DataSources.Doffin, Today));
    }

    [Fact]
    public async Task StartDate_NeverGoesBackFurtherThan24Months()
    {
        await SaveEarlierEvent(DataSources.Ted, new DateOnly(2020, 1, 1)); // a very old notice

        Assert.Equal(new DateOnly(2024, 11, 4), await CollectionPlan.StartDateAsync(_store, DataSources.Ted, Today));
    }

    // ---- Months ----

    [Fact]
    public void MonthWindows_SplitsIntoMonths_OldestFirst_EndingOnTheLastDay()
    {
        var windows = CollectionPlan.MonthWindows(new DateOnly(2026, 1, 15), new DateOnly(2026, 3, 3));

        Assert.Equal(
            [(new DateOnly(2026, 1, 15), new DateOnly(2026, 2, 14)), (new DateOnly(2026, 2, 15), new DateOnly(2026, 3, 3))],
            windows);
    }

    [Fact]
    public void MonthWindows_24Months_Gives25Pieces_WithNoGapsOrOverlaps()
    {
        var windows = CollectionPlan.MonthWindows(new DateOnly(2024, 11, 4), Today);

        Assert.Equal(25, windows.Count); // 24 whole months, plus 4 November 2026 itself
        for (var i = 1; i < windows.Count; i++)
        {
            Assert.Equal(windows[i - 1].To.AddDays(1), windows[i].From);
        }
        Assert.Equal(Today, windows[^1].To);
    }

    // ---- Today ----

    [Fact]
    public void TodayInNorway_JustAfterMidnight_IsAlreadyTheNextDay()
    {
        // 23:30 UTC on 4 November = 00:30 on 5 November in Norway (winter time, UTC+1).
        var lateEvening = ClockAt(new DateTimeOffset(2026, 11, 4, 23, 30, 0, TimeSpan.Zero));

        Assert.Equal(new DateOnly(2026, 11, 5), CollectionPlan.TodayInNorway(lateEvening));
    }
}
