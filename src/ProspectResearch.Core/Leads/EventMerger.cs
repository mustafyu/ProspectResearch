using System.Text.RegularExpressions;
using ProspectResearch.Core.Events;
using ProspectResearch.Core.Models;
using ProspectResearch.Core.Overview;
using ProspectResearch.Core.Relevance;

namespace ProspectResearch.Core.Leads;

/// <summary>
/// Shows each procurement once (big procurements are on both TED and Doffin; we keep both events in the
/// database, decided in E2a, and merge them here). Careful, because a wrong merge hides a real lead.
/// 1. Open tenders published again by the same source (a correction or a new deadline is a new notice) with
///    the same buyer and the same title: only the newest is kept (E7d).
/// 2. TED and Doffin: two events are only merged when they're from different sources, they match, and each
///    source has exactly ONE event with that match (a buyer with two tenders on the same day stays two leads).
///    - Open tenders match on the buyer's org number and the bid deadline, or else on the buyer and a project
///      number both titles have ("1263101", "U2940", "EFU-10988"; E7d), even when the deadlines differ.
///    - Contracts won match on the buyer's and the winner's org numbers, published within 30 days of each other.
/// Everything else (job ads, new companies, new leaders: one source each) is passed through as it is.
/// </summary>
public static partial class EventMerger
{
    /// <summary>How far apart TED's and Doffin's notices of the same award can be published.</summary>
    public const int AwardDaysApart = 30;

    /// <summary>The events as lead events, with TED/Doffin duplicates merged.</summary>
    /// <param name="rows">The events.</param>
    /// <param name="toLeadEvent">How to turn one event into a lead event (default: LeadEvent.From without a distance).</param>
    public static List<LeadEvent> Merge(IEnumerable<EventRow> rows, Func<EventRow, LeadEvent>? toLeadEvent = null)
    {
        toLeadEvent ??= row => LeadEvent.From(row);
        var all = KeepNewestTenders(rows);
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

        // Tenders not merged yet: same buyer and a project number in both titles (TED's deadline can differ
        // from Doffin's, and two tenders on the same deadline need their numbers to tell them apart).
        var byNumber = all
            .Where(r => r.Event.Type == EventType.OpenTender && r.Event.BuyerOrgNumber != null && !used.Contains(r))
            .SelectMany(r => ProjectNumbers(r.Event.Title).Select(number => (Row: r, Number: number)))
            .GroupBy(x => (x.Row.Event.BuyerOrgNumber, x.Number), x => x.Row);
        foreach (var group in byNumber)
        {
            var candidates = group.Where(r => !used.Contains(r)).Distinct().ToList();
            if (TryMerge(candidates, toLeadEvent) is { } pair)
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

    /// <summary>
    /// The rows without older copies of the same open tender: when one source has several tenders with the
    /// same buyer and the same title (ignoring case, spaces and punctuation), only the newest notice is kept
    /// (the latest deadline if they were published the same day). Other events are kept as they are.
    /// </summary>
    public static List<EventRow> KeepNewestTenders(IEnumerable<EventRow> rows)
    {
        var all = rows.ToList();
        var newest = all
            .Where(r => r.Event.Type == EventType.OpenTender)
            .GroupBy(r => (r.Event.Source, Buyer: r.Event.BuyerOrgNumber ?? Simplified(r.Event.BuyerName), Title: Simplified(r.Event.Title)))
            .Select(g => g
                .OrderByDescending(r => r.Event.PublishedOn)
                .ThenByDescending(r => r.Event.Deadline ?? DateOnly.MinValue)
                .ThenByDescending(r => r.Event.SourceId)
                .First())
            .ToHashSet();
        return all.Where(r => r.Event.Type != EventType.OpenTender || newest.Contains(r)).ToList();
    }

    /// <summary>
    /// The project numbers in a title: words of at least 4 letters, digits and hyphens with at least one digit,
    /// e.g. "1263101", "U2940", "EFU-10988", "114-BYM-2025", in capitals. A year alone ("2026") isn't one: many
    /// different tenders have the same year in their titles.
    /// </summary>
    public static List<string> ProjectNumbers(string title)
    {
        return ProjectNumber().Matches(title)
            .Select(m => m.Value.ToUpperInvariant())
            .Where(number => number.Any(char.IsDigit) && !Year().IsMatch(number))
            .Distinct()
            .ToList();
    }

    // Lower case, letters and digits only, single spaces: "Revheim skole - uværsskur" → "revheim skole uværsskur".
    private static string Simplified(string text)
    {
        return Regex.Replace(Regex.Replace(text.ToLowerInvariant(), @"[^\p{L}\p{N}]+", " "), @"\s+", " ").Trim();
    }

    // A word of letters, digits and hyphens, at least 4 long (not starting or ending with a hyphen).
    [GeneratedRegex(@"(?<![\p{L}\p{N}-])[\p{L}\p{N}][\p{L}\p{N}-]{2,}[\p{L}\p{N}](?![\p{L}\p{N}-])")]
    private static partial Regex ProjectNumber();

    // A year from 1900 to 2099, alone.
    [GeneratedRegex(@"^(19|20)\d\d$")]
    private static partial Regex Year();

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
            WinnersOnNotice = main.ValueNok != null ? main.WinnersOnNotice : other.WinnersOnNotice,
            CountyNumber = main.CountyNumber ?? other.CountyNumber,
            CountyFromBuyer = main.CountyNumber == null ? other.CountyFromBuyer : main.CountyFromBuyer,
            NewInAreaReason = main.NewInAreaReason ?? other.NewInAreaReason,
            PlaceName = main.PlaceName ?? other.PlaceName,
            PlaceBasis = main.PlaceName == null ? other.PlaceBasis : main.PlaceBasis,
            DistanceKm = main.DistanceKm ?? other.DistanceKm,
            NearestDepot = main.NearestDepot ?? other.NearestDepot,
            Work = MergeWork(main.Work, other.Work),
            // Usikker only if neither copy is a clear yes.
            IsUnsure = main.IsUnsure && other.IsUnsure,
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
