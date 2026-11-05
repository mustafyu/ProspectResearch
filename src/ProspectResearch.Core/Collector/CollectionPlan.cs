using ProspectResearch.Core.Events;

namespace ProspectResearch.Core.Collector;

/// <summary>
/// Which days a collection run reads, the same for every source (TED, Doffin):
/// the first run (nothing from that source saved yet) goes back 24 months, the "backfill" that gives award
/// history. Later runs start a week before the newest saved notice, so a notice published late is still
/// found; EventStore turns the overlap into updates, not duplicates. The period is read one month at a
/// time, oldest first, so a run that stops halfway keeps what it saved and the next run continues from there.
/// </summary>
public static class CollectionPlan
{
    /// <summary>How far back the first run goes (decided 2026-11-03).</summary>
    public const int BackfillMonths = 24;

    /// <summary>How many days before the newest saved notice a later run starts again.</summary>
    public const int OverlapDays = 7;

    // Norwegian time, so "today" is the Norwegian date, not the UTC one (they differ just after midnight).
    private static readonly TimeZoneInfo Norway = TimeZoneInfo.FindSystemTimeZoneById("Europe/Oslo");

    /// <summary>Today's date in Norway, by the given clock.</summary>
    public static DateOnly TodayInNorway(TimeProvider time)
    {
        return DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(time.GetUtcNow().UtcDateTime, Norway));
    }

    /// <summary>
    /// The first publication day to read for one source: 24 months back if nothing from it is saved yet,
    /// otherwise a week before its newest saved notice (but never further back than 24 months).
    /// "fromScratch" always goes 24 months back, e.g. to fill in data a newer version of the collector
    /// saves (like TED's bidders); saving again only updates what's there.
    /// </summary>
    public static async Task<DateOnly> StartDateAsync(EventStore store, string source, DateOnly today, bool fromScratch = false)
    {
        var backfillStart = today.AddMonths(-BackfillMonths);
        if (fromScratch)
        {
            return backfillStart;
        }

        var latest = await store.LatestPublishedOnAsync(source);
        if (latest == null)
        {
            return backfillStart;
        }

        var overlapStart = latest.Value.AddDays(-OverlapDays);
        return overlapStart > backfillStart ? overlapStart : backfillStart;
    }

    /// <summary>
    /// Splits a period into pieces of one month, oldest first, both days included:
    /// 15 Jan – 3 Mar gives 15 Jan – 14 Feb and 15 Feb – 3 Mar.
    /// </summary>
    public static List<(DateOnly From, DateOnly To)> MonthWindows(DateOnly from, DateOnly to)
    {
        var windows = new List<(DateOnly, DateOnly)>();
        for (var start = from; start <= to; start = start.AddMonths(1))
        {
            var end = start.AddMonths(1).AddDays(-1);
            windows.Add((start, end < to ? end : to));
        }
        return windows;
    }
}
