using ProspectResearch.Core.Events;
using ProspectResearch.Core.Fit;
using ProspectResearch.Core.Overview;
using ProspectResearch.Core.Relevance;

namespace ProspectResearch.Core.Leads;

/// <summary>Where one fact comes from: the source's name and a link to check it ("Sjekk").</summary>
public record EventSource(string Source, string Url);

/// <summary>
/// One thing that happened, as a lead shows it: one event, or the same procurement from TED and Doffin
/// merged into one (EventMerger), with a link to each source. The facts come from the main event (Doffin's
/// when there's one: its title is Norwegian); the other source only adds its link.
/// </summary>
public record LeadEvent
{
    public required EventType Type { get; init; }
    public required string Title { get; init; }
    public required DateOnly PublishedOn { get; init; }
    public DateOnly? Deadline { get; init; }
    public decimal? ValueNok { get; init; }

    /// <summary>
    /// For a contract won: how many companies won on the same notice (a framework agreement with several
    /// suppliers). The value is then the whole agreement's, not this company's share (E7d). 1 otherwise.
    /// </summary>
    public int WinnersOnNotice { get; init; } = 1;
    public required string BuyerName { get; init; }

    /// <summary>The county of the work, and whether it comes from the buyer's address (see EventOverview).</summary>
    public string? CountyNumber { get; init; }
    public bool CountyFromBuyer { get; init; }

    /// <summary>The work's municipality name (e.g. "Molde") and where that guess comes from; null if only the county is known.</summary>
    public string? PlaceName { get; init; }
    public WorkPlaceBasis PlaceBasis { get; init; }

    /// <summary>Straight-line km from the customer's nearest depot, and that depot; null if only the county is known.</summary>
    public double? DistanceKm { get; init; }
    public Depot? NearestDepot { get; init; }

    /// <summary>The "Ny i området" fact line for a contract won, or null.</summary>
    public string? NewInAreaReason { get; init; }

    /// <summary>
    /// Tenders and contracts: the kind of work, why, and whether it's a framework agreement (TenderRules).
    /// Null for job ads, new companies and new leaders.
    /// </summary>
    public TenderClass? Work { get; init; }

    /// <summary>
    /// Shown, but nobody can tell whether the work uses what this customer rents (FitResult.IsUnsure, Q5):
    /// tagged "usikker" on the page.
    /// </summary>
    public bool IsUnsure { get; init; }

    /// <summary>Every source that has it, main one first (e.g. Doffin, then TED).</summary>
    public required IReadOnlyList<EventSource> Sources { get; init; }

    /// <summary>A lead event from one event row (one source), with the distance the fit filter worked out (if any).</summary>
    public static LeadEvent From(EventRow row, FitResult? fit = null)
    {
        var e = row.Event;
        return new LeadEvent
        {
            Type = e.Type,
            Title = e.Title,
            PublishedOn = e.PublishedOn,
            Deadline = e.Deadline,
            ValueNok = e.ValueNok,
            BuyerName = e.BuyerName,
            CountyNumber = row.CountyNumber,
            CountyFromBuyer = row.CountyFromBuyer,
            NewInAreaReason = row.NewInAreaReason,
            Work = row.Work ?? TenderRules.Classify(e),
            PlaceName = row.WorkPlaceName,
            PlaceBasis = row.WorkPlaceBasis,
            DistanceKm = fit?.DistanceKm,
            NearestDepot = fit?.NearestDepot,
            IsUnsure = fit?.IsUnsure == true,
            Sources = [new EventSource(e.Source, e.SourceUrl)],
        };
    }
}
