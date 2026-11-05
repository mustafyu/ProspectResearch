using Microsoft.EntityFrameworkCore;
using ProspectResearch.Core.Data;

namespace ProspectResearch.Core.Collector;

/// <summary>
/// Reads and saves where each change feed was read up to (the "FeedCursors" table). Like EventStore, every
/// method opens its own short-lived database connection.
/// </summary>
public class FeedCursorStore
{
    private readonly DbContextOptions<ProspectDbContext> _options;

    // "string? databasePath = null" is optional: leave it out to use the default location.
    public FeedCursorStore(string? databasePath = null)
    {
        _options = ProspectDbContext.CreateOptions(databasePath);
    }

    /// <summary>Where the feed was read up to (UTC), or null if it was never read.</summary>
    public async Task<DateTime?> GetAsync(string feedName)
    {
        using var db = new ProspectDbContext(_options);
        var cursor = await db.FeedCursors.AsNoTracking().SingleOrDefaultAsync(c => c.Name == feedName);
        return cursor?.Position;
    }

    /// <summary>Remembers where the feed was read up to.</summary>
    public async Task SetAsync(string feedName, DateTime position)
    {
        using var db = new ProspectDbContext(_options);
        var cursor = await db.FeedCursors.SingleOrDefaultAsync(c => c.Name == feedName);
        if (cursor == null)
        {
            db.FeedCursors.Add(new FeedCursor { Name = feedName, Position = position });
        }
        else
        {
            cursor.Position = position;
        }
        await db.SaveChangesAsync();
    }
}
