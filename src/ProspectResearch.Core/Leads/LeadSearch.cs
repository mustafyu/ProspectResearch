using ProspectResearch.Core.Events;
using ProspectResearch.Core.Fit;
using ProspectResearch.Core.Models;
using ProspectResearch.Core.Overview;

namespace ProspectResearch.Core.Leads;

/// <summary>What one search found: the leads in order, and what the fit filter hid (by reason).</summary>
public record LeadSearchResult
{
    /// <summary>The leads, in the order to show them.</summary>
    public required IReadOnlyList<Lead> Leads { get; init; }

    /// <summary>Recent events the fit filter hid, by reason: how many events, and how many companies.</summary>
    public required IReadOnlyDictionary<FitReason, (int Events, int Companies)> Hidden { get; init; }

    /// <summary>
    /// The leads hidden because their kind of work doesn't use what the customer rents (FitReason.WorkKindNotRented),
    /// in the same order as Leads, so the user can check them ("Vis skjulte"). Other hidden events (outside the
    /// area, bankrupt, ...) are only counted.
    /// </summary>
    public IReadOnlyList<Lead> HiddenLeads { get; init; } = [];
}

/// <summary>
/// The search (E6, PRODUCT_DIRECTION.md "Pipeline per search"): a customer's setup in, the leads out.
/// 1. Fit filter (FitFilter): only events that fit the customer.
/// 2. Only recent events: an open tender until its deadline (or 3 weeks after it was published if it has no
///    deadline); a contract won for ContractWonDays after it was published; everything else for RecentDays.
/// 3. The same procurement from TED and Doffin merged (EventMerger).
/// 4. One lead per contractor (all its recent events) and one per open tender (a project).
/// 5. Sorted by timing: open tenders by deadline (earliest first, no deadline last), then contracts won,
///    then approved projects, then job ads / new companies / new leaders; newest first within a group.
/// 6. A risk flag per contractor (RiskRule), which never changes the order.
/// No points and no AI: the order is these rules only.
/// </summary>
public class LeadSearch
{
    /// <summary>
    /// How many days back a job ad, new company, new leader (and an open tender without a deadline) counts as
    /// recent (PRODUCT_DIRECTION.md: "roughly last 3 weeks"). A first guess.
    /// </summary>
    public const int RecentDays = 21;

    /// <summary>
    /// A contract won by at least this many companies on one notice (a framework agreement with several
    /// suppliers) is shown as one row for the notice, listing the winners, instead of one row per company (E7e).
    /// </summary>
    public const int SharedNoticeWinners = 3;

    /// <summary>
    /// How many days back a contract won counts as recent. Its own number, because the work after an award
    /// can start weeks or months later: a first guess (21, like the rest), to check with rental firms.
    /// </summary>
    public const int ContractWonDays = 21;

    // How far back to read: open tenders can be published months before their deadline.
    private const int ReadBackDays = 180;

    private readonly EventOverview _overview;

    public LeadSearch(EventOverview overview)
    {
        _overview = overview;
    }

    /// <summary>The leads for one customer, as of a day (normally today in Norway).</summary>
    public async Task<LeadSearchResult> SearchAsync(CustomerProfile profile, DateOnly today)
    {
        if (profile.Validate() is { Count: > 0 } problems)
        {
            throw new ArgumentException($"The customer setup isn't complete: {string.Join(", ", problems)}", nameof(profile));
        }

        var rows = await _overview.ListAsync(today.AddDays(-ReadBackDays));
        var recent = rows.Where(r => IsRecent(r, today)).ToList();

        // 1. The fit filter: keep what fits, count what doesn't.
        var checkedRows = recent.Select(r => (Row: r, Fit: FitFilter.Check(r, profile))).ToList();
        var hidden = checkedRows
            .Where(c => !c.Fit.Fits)
            .GroupBy(c => c.Fit.Reason)
            .ToDictionary(g => g.Key, g => (g.Count(), g.Select(c => c.Row.Event.ContractorOrgNumber).OfType<string>().Distinct().Count()));
        var fitting = checkedRows.Where(c => c.Fit.Fits).Select(c => c.Row).ToList();

        // Each event with its distance from the fit filter. (A record row is its own key: two rows are only
        // equal if they hold the very same saved event.)
        var fits = checkedRows.ToDictionary(c => c.Row, c => c.Fit);
        var winners = WinnersPerNotice(rows);
        LeadEvent ToLeadEvent(EventRow row) => LeadEvent.From(row, fits[row]) with
        {
            WinnersOnNotice = Math.Max(1, winners.GetValueOrDefault((row.Event.Source, row.Event.SourceId), []).Count),
        };

        var hiddenForWork = checkedRows.Where(c => c.Fit.Reason == FitReason.WorkKindNotRented).Select(c => c.Row).ToList();
        return new LeadSearchResult
        {
            Leads = BuildLeads(fitting, ToLeadEvent, winners),
            Hidden = hidden,
            HiddenLeads = BuildLeads(hiddenForWork, ToLeadEvent, winners),
        };
    }

    // Steps 3–5 for a set of rows: merge TED/Doffin duplicates, make the leads (projects, notices with several
    // winners, and contractors), and put them in timing order.
    private static List<Lead> BuildLeads(List<EventRow> rows, Func<EventRow, LeadEvent> toLeadEvent,
        Dictionary<(string Source, string SourceId), List<string>> winners)
    {
        var leads = new List<Lead>();

        // Contracts won by several companies on one notice: one row per notice (E7e).
        var shared = rows
            .Where(r => r.Event.Type == EventType.ContractWon
                        && winners.GetValueOrDefault((r.Event.Source, r.Event.SourceId), []).Count >= SharedNoticeWinners)
            .ToList();
        leads.AddRange(SharedNoticeLeads(shared, toLeadEvent, winners));
        rows = rows.Except(shared).ToList();
        var tenders = rows.Where(r => r.Event.Type == EventType.OpenTender);
        foreach (var tender in EventMerger.Merge(tenders, toLeadEvent))
        {
            leads.Add(new Lead
            {
                Category = LeadCategory.OpenTender,
                Name = tender.Title,
                Events = [tender],
                Risk = RiskRule.Assess(null),
            });
        }

        // Contractor events need a contractor (an award without a named winner isn't a lead).
        var contractorRows = rows.Where(r => r.Event.Type != EventType.OpenTender && r.Event.ContractorKey != "");
        foreach (var contractor in contractorRows.GroupBy(r => r.Event.ContractorKey))
        {
            var events = EventMerger.Merge(contractor, toLeadEvent)
                .OrderBy(e => CategoryOf(e.Type))
                .ThenByDescending(e => e.PublishedOn)
                .ToList();
            var organisation = contractor.Select(r => r.Contractor).FirstOrDefault(o => o != null);
            var first = contractor.First().Event;
            leads.Add(new Lead
            {
                Category = CategoryOf(events[0].Type),
                // Brønnøysund's registered name for the org number, if we have it: a source's own name can be
                // a recruiter's (NAV ads posted by an agency carry the client's org number) or an old name.
                Name = (organisation is { Found: true } ? organisation.Name : null) ?? first.ContractorName ?? "Ukjent firma",
                OrgNumber = first.ContractorOrgNumber,
                Contractor = organisation,
                Events = events,
                Risk = RiskRule.Assess(organisation),
            });
        }

        // 5. Timing order.
        return leads
            .OrderBy(l => l.Category)
            .ThenBy(l => l.Category == LeadCategory.OpenTender ? (l.Main.Deadline ?? DateOnly.MaxValue).DayNumber : -l.Main.PublishedOn.DayNumber)
            .ThenBy(l => l.Name)
            .ToList();
    }

    // The names of the companies that won on each award notice (one event per winner), by source and notice
    // ID: Brønnøysund's name when known, else the source's, in alphabetical order.
    private static Dictionary<(string Source, string SourceId), List<string>> WinnersPerNotice(IEnumerable<EventRow> rows)
    {
        return rows
            .Where(r => r.Event.Type == EventType.ContractWon && r.Event.ContractorKey != "")
            .GroupBy(r => (r.Event.Source, r.Event.SourceId))
            .ToDictionary(g => g.Key, g => g
                .GroupBy(r => r.Event.ContractorKey)
                .Select(WinnerName)
                .Order()
                .ToList());
    }

    // One winner's name: Brønnøysund's if known, else the source's.
    private static string WinnerName(IEnumerable<EventRow> rowsOfOneWinner)
    {
        foreach (var row in rowsOfOneWinner)
        {
            if (row.Contractor is { Found: true, Name: { } registered } && registered != "")
            {
                return registered;
            }
        }
        return rowsOfOneWinner.Select(r => r.Event.ContractorName).FirstOrDefault(n => !string.IsNullOrWhiteSpace(n)) ?? "Ukjent firma";
    }

    // One row per notice with several winners. The same agreement on TED and Doffin (same buyer, a winner in
    // common, published within EventMerger.AwardDaysApart) is one row with both links, Doffin's facts first.
    private static List<Lead> SharedNoticeLeads(List<EventRow> rows, Func<EventRow, LeadEvent> toLeadEvent,
        Dictionary<(string Source, string SourceId), List<string>> winners)
    {
        // One entry per notice (its first row stands for it), Doffin's notices first.
        var notices = rows
            .GroupBy(r => (r.Event.Source, r.Event.SourceId))
            .Select(g => (Key: g.Key, Row: g.First(), Winners: g.Select(r => r.Event.ContractorKey).ToHashSet()))
            .OrderBy(n => n.Key.Source == DataSources.Doffin ? 0 : 1)
            .ToList();

        var made = new List<(Lead Lead, EventRow Row, HashSet<string> Winners)>();
        foreach (var notice in notices)
        {
            var e = notice.Row.Event;
            var same = made.FindIndex(m => m.Row.Event.Source != e.Source
                && m.Row.Event.BuyerOrgNumber != null && m.Row.Event.BuyerOrgNumber == e.BuyerOrgNumber
                && m.Winners.Overlaps(notice.Winners)
                && Math.Abs(m.Row.Event.PublishedOn.DayNumber - e.PublishedOn.DayNumber) <= EventMerger.AwardDaysApart);
            if (same >= 0)
            {
                // The same agreement from the other source: only add its link to the row already made.
                var existing = made[same];
                var main = existing.Lead.Main;
                var withLink = main with { Sources = [.. main.Sources, .. toLeadEvent(notice.Row).Sources] };
                made[same] = (existing.Lead with { Events = [withLink] }, existing.Row, existing.Winners);
                continue;
            }

            var leadEvent = toLeadEvent(notice.Row);
            made.Add((new Lead
            {
                Category = LeadCategory.ContractWon,
                Name = leadEvent.Title,
                Events = [leadEvent],
                Risk = RiskRule.Assess(null),
                Winners = winners.GetValueOrDefault(notice.Key, []),
            }, notice.Row, notice.Winners));
        }
        return made.Select(m => m.Lead).ToList();
    }

    /// <summary>Which timing group an event type belongs to.</summary>
    public static LeadCategory CategoryOf(EventType type) => type switch
    {
        EventType.OpenTender => LeadCategory.OpenTender,
        EventType.ContractWon => LeadCategory.ContractWon,
        EventType.ApprovedProject => LeadCategory.ApprovedProject,
        _ => LeadCategory.Opener, // job ads, new companies, new leaders
    };

    // Step 2 for a row (see the public IsRecent below).
    private static bool IsRecent(EventRow row, DateOnly today) => IsRecent(row.Event, today);

    /// <summary>
    /// Whether an event is recent enough to be shown: an open tender until its deadline; a contract won for
    /// ContractWonDays; everything else for RecentDays. The AI check (E7c) uses it to only check what can be shown.
    /// </summary>
    public static bool IsRecent(TriggerEvent e, DateOnly today)
    {
        if (e.Type == EventType.OpenTender && e.Deadline is { } deadline)
        {
            return deadline >= today;
        }
        var days = e.Type == EventType.ContractWon ? ContractWonDays : RecentDays;
        return e.PublishedOn >= today.AddDays(-days) && e.PublishedOn <= today;
    }
}
