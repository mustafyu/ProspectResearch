using ProspectResearch.Core.Events;
using ProspectResearch.Core.Fit;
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
        LeadEvent ToLeadEvent(EventRow row) => LeadEvent.From(row, fits[row]);

        var hiddenForWork = checkedRows.Where(c => c.Fit.Reason == FitReason.WorkKindNotRented).Select(c => c.Row).ToList();
        return new LeadSearchResult
        {
            Leads = BuildLeads(fitting, ToLeadEvent),
            Hidden = hidden,
            HiddenLeads = BuildLeads(hiddenForWork, ToLeadEvent),
        };
    }

    // Steps 3–5 for a set of rows: merge TED/Doffin duplicates, make the leads (projects and contractors), and
    // put them in timing order.
    private static List<Lead> BuildLeads(List<EventRow> rows, Func<EventRow, LeadEvent> toLeadEvent)
    {
        var leads = new List<Lead>();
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
