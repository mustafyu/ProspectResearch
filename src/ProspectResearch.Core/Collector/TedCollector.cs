using ProspectResearch.Core.Events;
using ProspectResearch.Core.Models;
using ProspectResearch.Core.Ted;

namespace ProspectResearch.Core.Collector;

/// <summary>
/// Collects TED's Norwegian construction notices into the TriggerEvents table: fetch (TedClient), read each
/// award's full file for its real winners (TedAwardXml), turn into events (TedNoticeMapper), save without
/// duplicates (EventStore). It also saves everyone who bid on each award (EventStore.SaveBiddersAsync), for
/// "likely bidders" later. Which days it reads, and in which steps, is CollectionPlan's job.
/// The API's CollectorWorker runs it every 6 hours; the console's "collect" command runs it once by hand.
/// The first run takes about half an hour (one polite request per award).
/// </summary>
public class TedCollector : IEventCollector
{
    private readonly TedClient _ted;
    private readonly EventStore _store;
    private readonly TimeProvider _time;
    private readonly bool _fromScratch;

    // The TimeProvider is the clock; tests pass a pretend one. Leave it out to use the real clock.
    // "fromScratch" reads the whole 24 months again, even if newer notices are saved (see CollectionPlan).
    public TedCollector(TedClient ted, EventStore store, TimeProvider? time = null, bool fromScratch = false)
    {
        _ted = ted;
        _store = store;
        _time = time ?? TimeProvider.System;
        _fromScratch = fromScratch;
    }

    /// <inheritdoc />
    public string Source => DataSources.Ted;

    /// <inheritdoc />
    public async Task<CollectionSummary> CollectAsync(IProgress<string>? progress = null, CancellationToken cancellationToken = default)
    {
        var today = CollectionPlan.TodayInNorway(_time);
        var from = await CollectionPlan.StartDateAsync(_store, Source, today, _fromScratch);
        var summary = new CollectionSummary { Source = Source, From = from, To = today };

        foreach (var (monthFrom, monthTo) in CollectionPlan.MonthWindows(from, today))
        {
            var notices = await _ted.SearchConstructionNoticesAsync(monthFrom, monthTo, cancellationToken);

            var events = new List<TriggerEvent>();
            var bidders = new Dictionary<string, List<TenderBidder>>();
            foreach (var notice in notices)
            {
                // Awards: the real winners, and everyone who bid, are only in the notice's full file (see TedAwardXml).
                var awardParties = TedNoticeMapper.IsAward(notice)
                    ? await ReadAwardPartiesAsync(notice, summary, cancellationToken)
                    : null;
                if (awardParties is { Bidders.Count: > 0 })
                {
                    bidders[notice.PublicationNumber!.Trim()] = BiddersOf(awardParties);
                }

                var fromNotice = TedNoticeMapper.ToEvents(notice, awardParties);
                if (fromNotice.Count == 0)
                {
                    summary.CountSkipped(notice.NoticeType);
                }
                events.AddRange(fromNotice);
            }

            var (added, updated) = await _store.SaveAsync(events);
            await _store.SaveBiddersAsync(Source, bidders);
            summary.NoticesRead += notices.Count;
            summary.EventsAdded += added;
            summary.EventsUpdated += updated;
            progress?.Report($"{Source} {monthFrom:yyyy-MM-dd} – {monthTo:yyyy-MM-dd}: {notices.Count} notices, {added} new events, {updated} updated");
        }

        return summary;
    }

    // Everyone who bid, each marked with whether they won. (TedParty is a "record", so Contains compares the
    // name and org number, not whether it's the very same object.)
    private static List<TenderBidder> BiddersOf(TedAwardParties parties)
    {
        return parties.Bidders
            .Select(bidder => new TenderBidder { OrgNumber = bidder.OrgNumber, Name = bidder.Name, Won = parties.Winners.Contains(bidder) })
            .ToList();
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
}
