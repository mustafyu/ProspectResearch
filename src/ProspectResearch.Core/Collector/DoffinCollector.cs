using ProspectResearch.Core.Doffin;
using ProspectResearch.Core.Events;
using ProspectResearch.Core.Models;

namespace ProspectResearch.Core.Collector;

/// <summary>
/// Collects Doffin's construction notices (all of Norway, including the small jobs TED doesn't have) into
/// the TriggerEvents table: fetch (DoffinClient), turn into events (DoffinNoticeMapper), save without
/// duplicates (EventStore). Which days it reads, and in which steps, is CollectionPlan's job, like for TED.
/// Doffin names award winners itself, so unlike TED there's no extra request per award: the first
/// 24-month run is about 110 requests (about 5 minutes at Doffin's 30 per minute).
/// </summary>
public class DoffinCollector : IEventCollector
{
    private readonly DoffinClient _doffin;
    private readonly EventStore _store;
    private readonly TimeProvider _time;
    private readonly bool _fromScratch;

    // The TimeProvider is the clock; tests pass a pretend one. Leave it out to use the real clock.
    // "fromScratch" reads the whole 24 months again, even if newer notices are saved (see CollectionPlan).
    public DoffinCollector(DoffinClient doffin, EventStore store, TimeProvider? time = null, bool fromScratch = false)
    {
        _doffin = doffin;
        _store = store;
        _time = time ?? TimeProvider.System;
        _fromScratch = fromScratch;
    }

    /// <inheritdoc />
    public string Source => DataSources.Doffin;

    /// <inheritdoc />
    public async Task<CollectionSummary> CollectAsync(IProgress<string>? progress = null, CancellationToken cancellationToken = default)
    {
        var today = CollectionPlan.TodayInNorway(_time);
        var from = await CollectionPlan.StartDateAsync(_store, Source, today, _fromScratch);
        var summary = new CollectionSummary { Source = Source, From = from, To = today };

        foreach (var (monthFrom, monthTo) in CollectionPlan.MonthWindows(from, today))
        {
            var notices = await FetchAsync(monthFrom, monthTo, summary, cancellationToken);

            var events = new List<TriggerEvent>();
            foreach (var notice in notices)
            {
                var fromNotice = DoffinNoticeMapper.ToEvents(notice);
                if (fromNotice.Count == 0)
                {
                    summary.CountSkipped(notice.Type);
                }
                events.AddRange(fromNotice);
            }

            var (added, updated) = await _store.SaveAsync(events);
            summary.NoticesRead += notices.Count;
            summary.EventsAdded += added;
            summary.EventsUpdated += updated;
            progress?.Report($"{Source} {monthFrom:yyyy-MM-dd} – {monthTo:yyyy-MM-dd}: {notices.Count} notices, {added} new events, {updated} updated");
        }

        return summary;
    }

    // The notices issued in a period. If it has more than one Doffin query can read (1,000; a busy month
    // nationally is about 510), ask for each half instead, and halve again if needed. A single day with
    // more than 1,000 can't be split, so that error is passed on.
    private async Task<List<DoffinNotice>> FetchAsync(DateOnly from, DateOnly to, CollectionSummary summary, CancellationToken cancellationToken)
    {
        try
        {
            return await _doffin.SearchConstructionNoticesAsync(from, to, cancellationToken);
        }
        catch (DoffinTooManyHitsException) when (from < to)
        {
            summary.WindowsSplit++;
            var middle = from.AddDays((to.DayNumber - from.DayNumber) / 2);
            var firstHalf = await FetchAsync(from, middle, summary, cancellationToken);
            var secondHalf = await FetchAsync(middle.AddDays(1), to, summary, cancellationToken);
            return [.. firstHalf, .. secondHalf]; // ".." puts both lists' items into one new list
        }
    }
}
