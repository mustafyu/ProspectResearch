using ProspectResearch.Core.Events;
using ProspectResearch.Core.Models;

namespace ProspectResearch.Tests.Events;

/// <summary>
/// Tests for EventStore: the collector reads every source again and again, so saving the same notice
/// twice must update it, never duplicate it. Each test gets its own empty test database and a pretend clock.
/// </summary>
public class EventStoreTests : IAsyncLifetime
{
    private TestDatabase _db = null!;
    private Clock _clock = null!;
    private EventStore _store = null!;

    public async ValueTask InitializeAsync()
    {
        _db = await TestDatabase.CreateAsync();
        _clock = new Clock(new DateTimeOffset(2026, 11, 3, 12, 0, 0, TimeSpan.Zero));
        _store = new EventStore(_db.DatabasePath, _clock);
    }

    public async ValueTask DisposeAsync()
    {
        await _db.DisposeAsync();
    }

    // ---- Helpers ----

    // A pretend clock the test can move forward. ": TimeProvider" builds on .NET's clock class.
    private class Clock(DateTimeOffset now) : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = now;

        public override DateTimeOffset GetUtcNow() => Now;
    }

    private static TriggerEvent Tender(string sourceId, DateOnly? deadline = null)
    {
        return new TriggerEvent
        {
            Source = DataSources.Doffin,
            SourceId = sourceId,
            Type = EventType.OpenTender,
            Title = "Ny barnehage",
            PublishedOn = new DateOnly(2026, 10, 20),
            Deadline = deadline,
            BuyerName = "Sunndal kommune",
        };
    }

    private static TriggerEvent Award(string sourceId, string? winnerOrgNumber, string winnerName)
    {
        return new TriggerEvent
        {
            Source = DataSources.Ted,
            SourceId = sourceId,
            Type = EventType.ContractWon,
            Title = "Rehabilitering av skule",
            PublishedOn = new DateOnly(2026, 10, 25),
            BuyerName = "Sunndal kommune",
            ContractorName = winnerName,
            ContractorOrgNumber = winnerOrgNumber,
        };
    }

    // ---- Saving ----

    [Fact]
    public async Task Save_NewEvents_AreAdded_WithTheTimeTheyWereFirstSeen()
    {
        var (added, updated) = await _store.SaveAsync([Tender("2026-101"), Tender("2026-102")]);

        Assert.Equal((2, 0), (added, updated));
        var saved = await _store.ListPublishedSinceAsync(new DateOnly(2026, 1, 1));
        Assert.Equal(2, saved.Count);
        Assert.All(saved, e => Assert.Equal(_clock.Now.UtcDateTime, e.FirstSeenAt));
        Assert.All(saved, e => Assert.Equal(DateTimeKind.Utc, e.FirstSeenAt.Kind)); // read back as UTC
    }

    [Fact]
    public async Task Save_TheSameNoticeAgain_UpdatesIt_InsteadOfAddingASecondRow()
    {
        await _store.SaveAsync([Tender("2026-101", deadline: new DateOnly(2026, 11, 10))]);
        var firstSeen = _clock.Now.UtcDateTime;

        // Six hours later the collector reads Doffin again, and the buyer has moved the deadline.
        _clock.Now = _clock.Now.AddHours(6);
        var (added, updated) = await _store.SaveAsync([Tender("2026-101", deadline: new DateOnly(2026, 11, 17))]);

        Assert.Equal((0, 1), (added, updated));
        var saved = Assert.Single(await _store.ListPublishedSinceAsync(new DateOnly(2026, 1, 1)));
        Assert.Equal(new DateOnly(2026, 11, 17), saved.Deadline); // the new value
        Assert.Equal(firstSeen, saved.FirstSeenAt);                // still the first time
        Assert.Equal(_clock.Now.UtcDateTime, saved.LastSeenAt);    // seen again now
    }

    [Fact]
    public async Task Save_AnAwardWithTwoWinners_GivesOneEventPerWinner()
    {
        var (added, _) = await _store.SaveAsync(
        [
            Award("723841-2025", "959870373", "Aursnes Bygg AS"),
            Award("723841-2025", "914366240", "Eksempel Bygg AS"),
        ]);

        Assert.Equal(2, added);
    }

    [Fact]
    public async Task Save_TheSameEventTwiceInOneCall_SavesItOnce_TheLastOneWins()
    {
        var older = Tender("2026-101", deadline: new DateOnly(2026, 11, 10));
        var newer = Tender("2026-101", deadline: new DateOnly(2026, 11, 17));

        var (added, updated) = await _store.SaveAsync([older, newer]);

        Assert.Equal((1, 0), (added, updated));
        var saved = Assert.Single(await _store.ListPublishedSinceAsync(new DateOnly(2026, 1, 1)));
        Assert.Equal(new DateOnly(2026, 11, 17), saved.Deadline);
    }

    [Fact]
    public async Task Save_CleansUpOrgNumbers_AndDropsInvalidOnes()
    {
        var award = Award("723841-2025", "NO959870373MVA", "Aursnes Bygg AS");
        award.BuyerOrgNumber = "18034797"; // 8 digits: not an org number

        await _store.SaveAsync([award]);

        var saved = Assert.Single(await _store.ListPublishedSinceAsync(new DateOnly(2026, 1, 1)));
        Assert.Equal("959870373", saved.ContractorOrgNumber);
        Assert.Null(saved.BuyerOrgNumber);
    }

    [Fact]
    public async Task Save_AWinnerWithoutOrgNumber_IsMatchedByName_RegardlessOfCase()
    {
        await _store.SaveAsync([Award("723841-2025", null, "Aursnes Bygg AS")]);

        var (added, updated) = await _store.SaveAsync([Award("723841-2025", null, "AURSNES BYGG AS")]);

        Assert.Equal((0, 1), (added, updated));
    }

    [Fact]
    public async Task Save_AnEventWithoutSourceId_IsRefused()
    {
        await Assert.ThrowsAsync<ArgumentException>(() => _store.SaveAsync([Tender("")]));
    }

    // ---- Reading ----

    [Fact]
    public async Task ListPublishedSince_LeavesOutOlderEvents_NewestFirst()
    {
        var old = Tender("2026-001");
        old.PublishedOn = new DateOnly(2026, 9, 1);
        var recent = Tender("2026-102");
        recent.PublishedOn = new DateOnly(2026, 10, 30);
        await _store.SaveAsync([old, Tender("2026-101"), recent]);

        var saved = await _store.ListPublishedSinceAsync(new DateOnly(2026, 10, 1));

        Assert.Equal(["2026-102", "2026-101"], saved.Select(e => e.SourceId));
    }

    // ---- Bidders ----

    [Fact]
    public async Task SaveBidders_ReplacesANoticesBidders_InsteadOfAddingThemTwice()
    {
        var first = new Dictionary<string, List<TenderBidder>>
        {
            ["725241-2026"] = [new() { OrgNumber = "976 098 412", Name = "BMO Entreprenør AS", Won = true }, new() { Name = "Eksempel Bygg AS" }],
        };
        await _store.SaveBiddersAsync(DataSources.Ted, first);

        // The notice is read again (the collector's overlap): the same two bidders, so still two rows.
        await _store.SaveBiddersAsync(DataSources.Ted, first);

        var saved = await _store.ListBiddersAsync(DataSources.Ted, "725241-2026");
        Assert.Equal(2, saved.Count);
        Assert.Equal(("976098412", true), (saved[0].OrgNumber, saved[0].Won)); // org number cleaned up
        Assert.Equal((null, false), (saved[1].OrgNumber, saved[1].Won));
    }

    // ---- Org numbers for Brønnøysund ----

    [Fact]
    public async Task OrgNumbersToLookUp_AreTheWinners_AndTheBuyersOfTendersAndAwards()
    {
        var withCounty = Tender("2026-101");
        withCounty.CountyNumber = "15";
        withCounty.BuyerOrgNumber = "971278374";
        var withoutCounty = Tender("2026-102");
        withoutCounty.BuyerOrgNumber = "964983003";
        await _store.SaveAsync([withCounty, withoutCounty, Award("723841-2025", "959870373", "Aursnes Bygg AS")]);

        // Every buyer of a tender or award: a local buyer's municipality is where the work probably is.
        Assert.Equal(["959870373", "964983003", "971278374"], await _store.ListOrgNumbersToLookUpAsync());
    }

    [Fact]
    public async Task LatestPublishedOn_IsTheNewestDayForThatSource_OrNull()
    {
        Assert.Null(await _store.LatestPublishedOnAsync(DataSources.Doffin)); // nothing saved yet

        var recent = Tender("2026-102");
        recent.PublishedOn = new DateOnly(2026, 10, 30);
        var award = Award("723841-2025", "959870373", "Aursnes Bygg AS"); // TED, 25 October
        await _store.SaveAsync([Tender("2026-101"), recent, award]);

        Assert.Equal(new DateOnly(2026, 10, 30), await _store.LatestPublishedOnAsync(DataSources.Doffin));
        Assert.Equal(new DateOnly(2026, 10, 25), await _store.LatestPublishedOnAsync(DataSources.Ted));
    }
}
