using ProspectResearch.Core.Events;
using ProspectResearch.Core.Models;
using ProspectResearch.Core.Overview;
using ProspectResearch.Core.Relevance;

namespace ProspectResearch.Core.Leads;

/// <summary>
/// Merges the same procurement from TED and Doffin into one LeadEvent (big procurements are on both; we keep
/// both events in the database, decided in E2a, and merge them here). Careful, because a wrong merge hides a
/// real lead: two events are only merged when they're from different sources, they match, and each source
/// has exactly ONE event with that match (a buyer with two tenders on the same day stays two leads).
/// - Open tenders match on the buyer's org number and the bid deadline.
/// - Contracts won match on the buyer's and the winner's org numbers, published within 30 days of each other.
/// Everything else (job ads, new companies, new leaders: one source each) is passed through as it is.
/// </summary>
public static class EventMerger
{
    /// <summary>How far apart TED's and Doffin's notices of the same award can be published.</summary>
    public const int AwardDaysApart = 30;

    /// <summary>The events as lead events, with TED/Doffin duplicates merged.</summary>
    /// <param name="rows">The events.</param>
    /// <param name="toLeadEvent">How to turn one event into a lead event (default: LeadEvent.From without a distance).</param>
    public static List<LeadEvent> Merge(IEnumerable<EventRow> rows, Func<EventRow, LeadEvent>? toLeadEvent = null)
    {
        toLeadEvent ??= row => LeadEvent.From(row);
        var all = rows.ToList();
        var merged = new List<LeadEvent>();
        var used = new HashSet<EventRow>();

        // Tenders: same buyer and same deadline.
        foreach (var group in all
                     .Where(r => r.Event.Type == EventType.OpenTender && r.Event.BuyerOrgNumber != null && r.Event.Deadline != null)
                     .GroupBy(r => (r.Event.BuyerOrgNumber, r.Event.Deadline)))
        {
            if (TryMerge(group.ToList(), toLeadEvent) is { } pair)
            {
                merged.Add(pair.Merged);
                used.UnionWith(pair.Rows);
            }
        }

        // Awards: same buyer and winner, and the two notices close in time.
        foreach (var group in all
                     .Where(r => r.Event.Type == EventType.ContractWon && r.Event.BuyerOrgNumber != null && r.Event.ContractorOrgNumber != null)
                     .GroupBy(r => (r.Event.BuyerOrgNumber, r.Event.ContractorOrgNumber)))
        {
            var candidates = group.ToList();
            if (TryMerge(candidates, toLeadEvent) is { } pair
                && Math.Abs(pair.Rows[0].Event.PublishedOn.DayNumber - pair.Rows[1].Event.PublishedOn.DayNumber) <= AwardDaysApart)
            {
                merged.Add(pair.Merged);
                used.UnionWith(pair.Rows);
            }
        }

        // Everything not merged stays as it is.
        merged.AddRange(all.Where(r => !used.Contains(r)).Select(toLeadEvent));
        return merged;
    }

    // Two rows from two different sources, one each: merged, with Doffin's facts (Norwegian title) first.
    private static (LeadEvent Merged, List<EventRow> Rows)? TryMerge(List<EventRow> rows, Func<EventRow, LeadEvent> toLeadEvent)
    {
        var bySource = rows.GroupBy(r => r.Event.Source).ToList();
        if (rows.Count != 2 || bySource.Count != 2)
        {
            return null; // one source only, or more than one event per source: don't guess
        }

        var ordered = rows.OrderBy(r => r.Event.Source == DataSources.Doffin ? 0 : 1).ToList();
        var main = toLeadEvent(ordered[0]);
        var other = toLeadEvent(ordered[1]);
        return (main with
        {
            ValueNok = main.ValueNok ?? other.ValueNok,
            CountyNumber = main.CountyNumber ?? other.CountyNumber,
            CountyFromBuyer = main.CountyNumber == null ? other.CountyFromBuyer : main.CountyFromBuyer,
            NewInAreaReason = main.NewInAreaReason ?? other.NewInAreaReason,
            PlaceName = main.PlaceName ?? other.PlaceName,
            PlaceBasis = main.PlaceName == null ? other.PlaceBasis : main.PlaceBasis,
            DistanceKm = main.DistanceKm ?? other.DistanceKm,
            NearestDepot = main.NearestDepot ?? other.NearestDepot,
            Work = MergeWork(main.Work, other.Work),
            Sources = [.. main.Sources, .. other.Sources],
        }, ordered);
    }

    // The main source's kind of work, unless only the other source's rules could tell; a framework agreement
    // if either source says so.
    private static TenderClass? MergeWork(TenderClass? main, TenderClass? other)
    {
        var work = main;
        if ((main == null || main.Kind == WorkKind.Unclear) && other != null)
        {
            work = other;
        }
        var framework = main?.IsFrameworkAgreement == true || other?.IsFrameworkAgreement == true;
        return work == null ? null : work with { IsFrameworkAgreement = framework };
    }
}
