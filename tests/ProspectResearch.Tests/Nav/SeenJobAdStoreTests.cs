using ProspectResearch.Core.Nav;

namespace ProspectResearch.Tests.Nav;

/// <summary>
/// Tests for SeenJobAdStore: it remembers which ads were checked (each once), knows where the feed was read
/// up to, and forgets ads checked more than 60 days ago.
/// </summary>
public class SeenJobAdStoreTests : IAsyncLifetime
{
    private TestDatabase _db = null!;
    private Clock _clock = null!;
    private SeenJobAdStore _store = null!;

    public async ValueTask InitializeAsync()
    {
        _db = await TestDatabase.CreateAsync();
        _clock = new Clock(new DateTimeOffset(2026, 11, 5, 12, 0, 0, TimeSpan.Zero));
        _store = new SeenJobAdStore(_db.DatabasePath, _clock);
    }

    public async ValueTask DisposeAsync()
    {
        await _db.DisposeAsync();
    }

    private class Clock(DateTimeOffset now) : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = now;
        public override DateTimeOffset GetUtcNow() => Now;
    }

    private static readonly DateTime Monday = new(2026, 11, 2, 8, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime Tuesday = new(2026, 11, 3, 9, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task Add_RemembersEachAdOnce_AndKnowsWhereTheFeedGotTo()
    {
        Assert.Null(await _store.LatestFeedModifiedAtAsync()); // nothing checked yet

        await _store.AddAsync([("a", Monday), ("b", Tuesday), ("a", Monday)]);
        await _store.AddAsync([("b", Tuesday)]); // already there: left as it is

        Assert.Equal(["a", "b"], (await _store.WhichAreSeenAsync(["a", "b", "c"])).Order());
        Assert.Equal(Tuesday, await _store.LatestFeedModifiedAtAsync());
    }

    [Fact]
    public async Task RemoveOld_ForgetsAdsCheckedMoreThan60DaysAgo()
    {
        await _store.AddAsync([("old", Monday)]);
        _clock.Now = _clock.Now.AddDays(30);
        await _store.AddAsync([("newer", Tuesday)]);

        _clock.Now = _clock.Now.AddDays(31); // "old" was checked 61 days ago, "newer" 31
        var removed = await _store.RemoveOldAsync();

        Assert.Equal(1, removed);
        Assert.Equal(["newer"], await _store.WhichAreSeenAsync(["old", "newer"]));
    }
}
