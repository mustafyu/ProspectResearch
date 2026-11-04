namespace ProspectResearch.Core.Collector;

/// <summary>
/// What one collection run did, for the console and the API's log: which days it read, how many notices,
/// how many events were new or updated, and which notices gave no event (counted by notice type).
/// Normal skips are early notices like "pin-only"; a skipped "cn-standard" or "can-standard" means a notice
/// we couldn't read (no ID or date), so a change in the source's format shows up here.
/// </summary>
public class CollectionSummary
{
    /// <summary>Which source was read, e.g. DataSources.Ted.</summary>
    public string Source { get; init; } = "";

    /// <summary>The first and last publication day that was read (both included).</summary>
    public DateOnly From { get; init; }
    public DateOnly To { get; init; }

    public int NoticesRead { get; set; }
    public int EventsAdded { get; set; }
    public int EventsUpdated { get; set; }

    /// <summary>
    /// TED only: awards whose full notice file couldn't be fetched or read, so only the winners' names were
    /// saved (no org numbers). A few now and then is normal; many means TED's files have changed.
    /// </summary>
    public int AwardsWithoutFile { get; set; }

    /// <summary>
    /// Doffin only: how many times a month had too many notices for one query (Doffin answers at most
    /// 1,000) and was split into smaller pieces. 0 is normal.
    /// </summary>
    public int WindowsSplit { get; set; }

    /// <summary>Notices that gave no event, by notice type ("" if the notice had no type).</summary>
    public Dictionary<string, int> SkippedByType { get; } = new();

    /// <summary>Counts one notice that gave no event.</summary>
    public void CountSkipped(string? noticeType)
    {
        var type = noticeType ?? "";
        // GetValueOrDefault gives 0 the first time a type is seen.
        SkippedByType[type] = SkippedByType.GetValueOrDefault(type) + 1;
    }

    /// <summary>One line for the log, e.g. "TED 2026-10-28 – 2026-11-04: 41 notices, 3 new events, 30 updated, skipped: pin-only 8".</summary>
    public override string ToString()
    {
        var skipped = SkippedByType.Count == 0
            ? "none"
            : string.Join(", ", SkippedByType.OrderByDescending(s => s.Value).Select(s => $"{s.Key} {s.Value}"));
        // The source-specific counts are only shown when they're not 0, to keep the line short.
        var withoutFile = AwardsWithoutFile > 0 ? $", awards without their file: {AwardsWithoutFile}" : "";
        var split = WindowsSplit > 0 ? $", months split: {WindowsSplit}" : "";
        return $"{Source} {From:yyyy-MM-dd} – {To:yyyy-MM-dd}: {NoticesRead} notices, {EventsAdded} new events, "
            + $"{EventsUpdated} updated{withoutFile}{split}, skipped: {skipped}";
    }
}
