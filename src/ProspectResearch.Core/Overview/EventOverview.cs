using ProspectResearch.Core.Events;
using ProspectResearch.Core.Organisations;

namespace ProspectResearch.Core.Overview;

/// <summary>
/// One event as it's shown: the event exactly as the source wrote it, plus what Brønnøysund adds.
/// </summary>
/// <param name="Event">The saved event (source, title, dates, buyer, contractor, ...).</param>
/// <param name="CountyNumber">The county of the work: the source's, or else the local buyer's (see CountyFromBuyer).</param>
/// <param name="CountyFromBuyer">True if the source gave no county and it comes from the buyer's address.</param>
/// <param name="Contractor">What Brønnøysund says about the winner, if it's looked up (null otherwise).</param>
/// <param name="NewInAreaReason">The "Ny i området" fact line, or null if the tag doesn't apply.</param>
public record EventRow(
    TriggerEvent Event,
    string? CountyNumber,
    bool CountyFromBuyer,
    Organisation? Contractor,
    string? NewInAreaReason);

/// <summary>
/// Reads events together with the Brønnøysund facts about their buyers and winners, and works out what
/// needs both: the county when the source didn't give one (from the buyer's address, only for local buyers
/// like municipalities), and the "Ny i området" tag (NewInAreaRule). Nothing here is saved: the events stay
/// as the sources wrote them, so the next collection run can't overwrite these facts. The console's
/// "events" command uses it now; the search (E6) will use it later.
/// </summary>
public class EventOverview
{
    private readonly EventStore _events;
    private readonly OrganisationStore _organisations;

    public EventOverview(EventStore events, OrganisationStore organisations)
    {
        _events = events;
        _organisations = organisations;
    }

    /// <summary>
    /// The events published on or after a day, newest first, optionally only those in one county.
    /// </summary>
    /// <param name="since">The first publication day to include.</param>
    /// <param name="countyNumber">Only events in this county (2 digits, e.g. "15"), or null for all of Norway.</param>
    public async Task<List<EventRow>> ListAsync(DateOnly since, string? countyNumber = null)
    {
        var events = await _events.ListPublishedSinceAsync(since);

        var orgNumbers = events
            .SelectMany(e => new[] { e.BuyerOrgNumber, e.ContractorOrgNumber })
            .OfType<string>(); // drops the nulls
        var organisations = await _organisations.GetManyAsync(orgNumbers);

        var rows = events.Select(e => RowFor(e, organisations));
        return countyNumber == null ? rows.ToList() : rows.Where(r => r.CountyNumber == countyNumber).ToList();
    }

    /// <summary>One event's row, given the Brønnøysund facts about its organisations (by org number).</summary>
    public static EventRow RowFor(TriggerEvent e, IReadOnlyDictionary<string, Organisation> organisations)
    {
        var buyer = e.BuyerOrgNumber != null ? organisations.GetValueOrDefault(e.BuyerOrgNumber) : null;
        var contractor = e.ContractorOrgNumber != null ? organisations.GetValueOrDefault(e.ContractorOrgNumber) : null;

        // The source's county first. Only a local buyer's address says where it builds (see Organisation).
        var county = e.CountyNumber;
        var fromBuyer = false;
        if (county == null && buyer is { Found: true, IsLocalPublicBody: true, CountyNumber: not null })
        {
            county = buyer.CountyNumber;
            fromBuyer = true;
        }

        var reason = e.Type == EventType.ContractWon ? NewInAreaRule.Reason(county, contractor) : null;
        return new EventRow(e, county, fromBuyer, contractor, reason);
    }
}
