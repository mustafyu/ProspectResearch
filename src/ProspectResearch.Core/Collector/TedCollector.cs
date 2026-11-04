using ProspectResearch.Core.Events;
using ProspectResearch.Core.Models;
using ProspectResearch.Core.Ted;

namespace ProspectResearch.Core.Collector;

/// <summary>
/// Collects TED's Norwegian construction notices into the TriggerEvents table: fetch (TedClient), read each
/// award's full file for its real winners (TedAwardXml), turn into events (TedNoticeMapper), save without
/// duplicates (EventStore). The API's CollectorWorker runs it every 6 hours; the console's "collect" command
/// runs it once by hand. The first run takes about half an hour (one polite request per award).
///
/// Where it starts: the first run (nothing from TED saved yet) goes back 24 months, the "backfill" that
/// gives award history. Later runs start a week before the newest saved notice, so a notice TED publishes
/// late is still found; EventStore turns the overlap into updates, not duplicates.
/// It reads one month at a time, oldest first, and saves after each month. So a run that's stopped halfway
/// (Ctrl+C, a restart, TED down) keeps what it saved, and the next run continues from there.
/// </summary>
public class TedCollector
{
    /// <summary>How far back the first run goes (decided 2026-11-03).</summary>
    public const int BackfillMonths = 24;

    /// <summary>How many days before the newest saved notice a later run starts again.</summary>
    public const int OverlapDays = 7;

    // Norwegian time, so "today" is the Norwegian date, not the UTC one (they differ just after midnight).
    private static readonly TimeZoneInfo Norway = TimeZoneInfo.FindSystemTimeZoneById("Europe/Oslo");

    private readonly TedClient _ted;
    private readonly EventStore _store;
    private readonly TimeProvider _time;

    // The TimeProvider is the clock; tests pass a pretend one. Leave it out to use the real clock.
    public TedCollector(TedClient ted, EventStore store, TimeProvider? time = null)
    {
        _ted = ted;
        _store = store;
        _time = time ?? TimeProvider.System;
    }

    /// <summary>
    /// Fetches and saves everything new since the last run (or the last 24 months on the first run).
    /// Reports one line per month to "progress", if given. Errors from TED (HttpRequestException) are passed
    /// on; what was saved before them stays saved.
    /// </summary>
    public async Task<CollectionSummary> CollectAsync(IProgress<string>? progress = null, CancellationToken cancellationToken = default)
    {
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(_time.GetUtcNow().UtcDateTime, Norway));
        var from = await StartDateAsync(today);
        var summary = new CollectionSummary { Source = DataSources.Ted, From = from, To = today };

        foreach (var (monthFrom, monthTo) in MonthWindows(from, today))
        {
            var notices = await _ted.SearchConstructionNoticesAsync(monthFrom, monthTo, cancellationToken);

            var events = new List<TriggerEvent>();
            foreach (var notice in notices)
            {
                // Awards: the real winners are only in the notice's full file (see TedAwardXml).
                var awardParties = TedNoticeMapper.IsAward(notice)
                    ? await ReadAwardPartiesAsync(notice, summary, cancellationToken)
                    : null;

                var fromNotice = TedNoticeMapper.ToEvents(notice, awardParties);
                if (fromNotice.Count == 0)
                {
                    summary.CountSkipped(notice.NoticeType);
                }
                events.AddRange(fromNotice);
            }

            var (added, updated) = await _store.SaveAsync(events);
            summary.NoticesRead += notices.Count;
            summary.EventsAdded += added;
            summary.EventsUpdated += updated;
            progress?.Report($"TED {monthFrom:yyyy-MM-dd} – {monthTo:yyyy-MM-dd}: {notices.Count} notices, {added} new events, {updated} updated");
        }

        return summary;
    }

    // Fetches and reads an award's full file. If that fails (TED doesn't have it, it's down, or the file isn't
    // XML), the award is still saved, with only the winners' names from the search (see TedNoticeMapper),
    // and counted in the summary. One missing file must not stop the whole run.
    private async Task<TedAwardParties?> ReadAwardPartiesAsync(TedNotice notice, CollectionSummary summary, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(notice.PublicationNumber))
        {
            return null; // TedNoticeMapper skips notices without an ID anyway
        }

        try
        {
            var xml = await _ted.GetNoticeXmlAsync(notice.PublicationNumber.Trim(), cancellationToken);
            return TedAwardXml.Read(xml);
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested
                                   && ex is HttpRequestException or TaskCanceledException or System.Xml.XmlException)
        {
            summary.AwardsWithoutFile++;
            return null;
        }
    }

    /// <summary>
    /// The first publication day to read: 24 months back if nothing from TED is saved yet, otherwise a week
    /// before the newest saved notice (but never further back than 24 months).
    /// </summary>
    public async Task<DateOnly> StartDateAsync(DateOnly today)
    {
        var backfillStart = today.AddMonths(-BackfillMonths);
        var latest = await _store.LatestPublishedOnAsync(DataSources.Ted);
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
