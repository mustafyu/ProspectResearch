namespace ProspectResearch.Core.Collector;

/// <summary>
/// Where a change feed was read up to: one row in the "FeedCursors" table, by feed name. The next run reads
/// on from here. Used for Brønnøysund's role change feed (LeaderWatcher); FeedCursorStore reads and saves it.
/// </summary>
public class FeedCursor
{
    /// <summary>Which feed, e.g. "brreg-roles". The key.</summary>
    public string Name { get; set; } = "";

    /// <summary>The time of the last change read (UTC).</summary>
    public DateTime Position { get; set; }
}
