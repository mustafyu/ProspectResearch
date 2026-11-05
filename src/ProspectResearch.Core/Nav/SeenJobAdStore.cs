using Microsoft.EntityFrameworkCore;
using ProspectResearch.Core.Data;

namespace ProspectResearch.Core.Nav;

/// <summary>
/// Saves and reads the "SeenJobAds" table (the NAV ads the collector has already checked). Like EventStore,
/// every method opens its own short-lived database connection.
/// </summary>
public class SeenJobAdStore
{
    /// <summary>How long a checked ad is remembered. Longer than the collector's 3-week window, so an old ad
    /// that NAV changes again isn't fetched again.</summary>
    public static readonly TimeSpan KeepFor = TimeSpan.FromDays(60);

    private readonly DbContextOptions<ProspectDbContext> _options;
    private readonly TimeProvider _time;

    // "string? databasePath = null" is optional: leave it out to use the default location.
    public SeenJobAdStore(string? databasePath = null, TimeProvider? time = null)
    {
        _options = ProspectDbContext.CreateOptions(databasePath);
        _time = time ?? TimeProvider.System;
    }

    private ProspectDbContext CreateDb()
    {
        return new ProspectDbContext(_options);
    }

    /// <summary>Which of these ad IDs have been checked before.</summary>
    public async Task<HashSet<string>> WhichAreSeenAsync(IEnumerable<string> uuids)
    {
        var wanted = uuids.Distinct().ToList();
        using var db = CreateDb();
        var seen = await db.SeenJobAds.Where(a => wanted.Contains(a.Uuid)).Select(a => a.Uuid).ToListAsync();
        return seen.ToHashSet();
    }

    /// <summary>Remembers these ads as checked (an ad already in the list is left as it is).</summary>
    public async Task AddAsync(IEnumerable<(string Uuid, DateTime FeedModifiedAt)> ads)
    {
        var now = _time.GetUtcNow().UtcDateTime;
        var unique = ads.DistinctBy(a => a.Uuid).ToList();
        if (unique.Count == 0)
        {
            return;
        }

        using var db = CreateDb();
        var uuids = unique.Select(a => a.Uuid).ToList();
        var already = (await db.SeenJobAds.Where(a => uuids.Contains(a.Uuid)).Select(a => a.Uuid).ToListAsync()).ToHashSet();
        foreach (var ad in unique.Where(a => !already.Contains(a.Uuid)))
        {
            db.SeenJobAds.Add(new SeenJobAd { Uuid = ad.Uuid, FeedModifiedAt = ad.FeedModifiedAt, SeenAt = now });
        }
        await db.SaveChangesAsync();
    }

    /// <summary>The newest "last changed" time of a checked ad (UTC), or null if none is saved: where the
    /// feed was read up to.</summary>
    public async Task<DateTime?> LatestFeedModifiedAtAsync()
    {
        using var db = CreateDb();
        return await db.SeenJobAds.MaxAsync(a => (DateTime?)a.FeedModifiedAt);
    }

    /// <summary>Forgets ads checked more than KeepFor ago, so the list doesn't grow forever. Returns how many.</summary>
    public async Task<int> RemoveOldAsync()
    {
        var cutoff = _time.GetUtcNow().UtcDateTime - KeepFor;
        using var db = CreateDb();
        // ExecuteDeleteAsync deletes straight in the database, without loading the rows first.
        return await db.SeenJobAds.Where(a => a.SeenAt < cutoff).ExecuteDeleteAsync();
    }
}
