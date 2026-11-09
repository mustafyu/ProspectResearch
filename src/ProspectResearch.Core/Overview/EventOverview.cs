using ProspectResearch.Core.Events;
using ProspectResearch.Core.Geo;
using ProspectResearch.Core.Organisations;
using ProspectResearch.Core.Regions;
using ProspectResearch.Core.Relevance;

namespace ProspectResearch.Core.Overview;

/// <summary>Where the best guess of the work's place comes from (shown next to it, so the user knows).</summary>
public enum WorkPlaceBasis
{
    /// <summary>No municipality known: at most the county.</summary>
    None,

    /// <summary>The source gave the municipality (e.g. a new company's address).</summary>
    Source,

    /// <summary>The buyer's municipality (a local buyer: municipality, county authority, ...).</summary>
    Buyer,

    /// <summary>The company's own municipality (job ads, new companies, new leaders: the lead is the company).</summary>
    Company,

    /// <summary>The county is one municipality (Oslo), so the county says where the work is (E7d).</summary>
    County,

    /// <summary>
    /// A national buyer (NationalBuyers) whose notice only gives the county of its own head office: where the
    /// work is isn't known ("sted ikke kjent"; E7e). The county is kept for the delivery area, without a distance.
    /// </summary>
    BuyersHeadOffice,
}

/// <summary>
/// One event as it's shown: the event exactly as the source wrote it, plus what Brønnøysund and Kartverket add.
/// </summary>
/// <param name="Event">The saved event (source, title, dates, buyer, contractor, ...).</param>
/// <param name="CountyNumber">The county of the work: the source's, or else the local buyer's (see CountyFromBuyer).</param>
/// <param name="CountyFromBuyer">True if the source gave no county and it comes from the buyer's address.</param>
/// <param name="Contractor">What Brønnøysund says about the winner, if it's looked up (null otherwise).</param>
/// <param name="NewInAreaReason">The "Ny i området" fact line, or null if the tag doesn't apply.</param>
/// <param name="WorkMunicipalityNumber">The best guess of the work's municipality, or null (see WorkPlaceBasis).</param>
/// <param name="WorkPlaceName">That municipality's name, e.g. "Molde".</param>
/// <param name="WorkPoint">A point in that municipality, for distances (null if not known).</param>
/// <param name="WorkPlaceBasis">Where the municipality comes from.</param>
/// <param name="Work">
/// Tenders and contracts: the kind of work (TenderRules, plus the AI check when the rules can't tell; E7c).
/// Null for the other events, and in rows made without EventOverview (then the fit filter asks TenderRules).
/// </param>
public record EventRow(
    TriggerEvent Event,
    string? CountyNumber,
    bool CountyFromBuyer,
    Organisation? Contractor,
    string? NewInAreaReason,
    string? WorkMunicipalityNumber = null,
    string? WorkPlaceName = null,
    GeoPoint? WorkPoint = null,
    WorkPlaceBasis WorkPlaceBasis = WorkPlaceBasis.None,
    TenderClass? Work = null);

/// <summary>
/// Reads events together with the Brønnøysund facts about their buyers and winners and Kartverket's
/// municipality points, and works out what needs them:
/// - the county when the source didn't give one (from the buyer's address, only for local buyers);
/// - the best guess of the work's municipality: the source's; for tenders and contracts a local buyer's (if in
///   the work's county); for job ads, new companies and new leaders the company's own (if in that county);
/// - the "Ny i området" tag (NewInAreaRule), by distance when the work's municipality is known;
/// - the kind of work of tenders and contracts: the rules, or the AI's saved check when they can't tell (E7c).
/// Nothing here is saved: the events stay as the sources wrote them, so the next collection run can't
/// overwrite these facts. LeadSearch and the console's "events" command use it.
/// </summary>
public class EventOverview
{
    private readonly EventStore _events;
    private readonly OrganisationStore _organisations;
    private readonly MunicipalityPointStore _points;
    private readonly TenderCheckStore? _checks;

    // "checks" is optional: without it, only the rules decide the kind of work (as before the AI check).
    public EventOverview(EventStore events, OrganisationStore organisations, MunicipalityPointStore points,
        TenderCheckStore? checks = null)
    {
        _events = events;
        _organisations = organisations;
        _points = points;
        _checks = checks;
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
        var points = await _points.GetAllAsync();
        var checks = _checks != null ? await _checks.GetAllAsync() : [];

        var rows = events.Select(e => RowFor(e, organisations, points, checks.GetValueOrDefault((e.Source, e.SourceId))));
        return countyNumber == null ? rows.ToList() : rows.Where(r => r.CountyNumber == countyNumber).ToList();
    }

    /// <summary>
    /// One event's row, given the Brønnøysund facts about its organisations (by org number), the
    /// municipality points (by municipality number; may be empty) and the AI's check of the notice (if any).
    /// </summary>
    public static EventRow RowFor(TriggerEvent e, IReadOnlyDictionary<string, Organisation> organisations,
        IReadOnlyDictionary<string, MunicipalityPoint>? points = null, TenderCheck? check = null)
    {
        points ??= new Dictionary<string, MunicipalityPoint>();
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

        // A national buyer whose notice only names the county of its head office: the place isn't known.
        var headOfficeOnly = e.MunicipalityNumber == null && NationalBuyers.IsNational(e.BuyerName)
            && buyer is { Found: true } && buyer.CountyNumber != null && buyer.CountyNumber == county;

        var (municipality, basis) = headOfficeOnly
            ? (null, WorkPlaceBasis.BuyersHeadOffice)
            : WorkMunicipality(e, county, buyer, contractor);
        var point = municipality != null ? points.GetValueOrDefault(municipality) : null;

        var reason = e.Type == EventType.ContractWon ? NewInAreaRule.Reason(county, point?.Point, contractor, points) : null;
        return new EventRow(e, county, fromBuyer, contractor, reason,
            point != null ? municipality : null, point?.Name, point?.Point,
            point != null || headOfficeOnly ? basis : WorkPlaceBasis.None,
            TenderRules.Classify(e, check));
    }

    // The best guess of the work's municipality, and where it comes from. A guess from the buyer or the
    // company is only used if it's in the work's county (or the county isn't known): a national company's
    // head office in Oslo says nothing about a job ad in Bergen.
    private static (string? Municipality, WorkPlaceBasis Basis) WorkMunicipality(
        TriggerEvent e, string? county, Organisation? buyer, Organisation? contractor)
    {
        if (e.MunicipalityNumber != null)
        {
            return (e.MunicipalityNumber, WorkPlaceBasis.Source);
        }

        bool InCounty(Organisation o) => county == null || Counties.OfMunicipality(o.MunicipalityNumber) == county;

        if (e.Type is EventType.OpenTender or EventType.ContractWon
            && buyer is { Found: true, IsLocalPublicBody: true, MunicipalityNumber: not null } && InCounty(buyer))
        {
            return (buyer.MunicipalityNumber, WorkPlaceBasis.Buyer);
        }

        if (e.Type is EventType.JobAd or EventType.NewCompany or EventType.NewLeader
            && contractor is { Found: true, MunicipalityNumber: not null } && InCounty(contractor))
        {
            return (contractor.MunicipalityNumber, WorkPlaceBasis.Company);
        }

        // Oslo is both a county and a municipality: "county Oslo" is "Oslo municipality".
        if (Counties.OnlyMunicipalityOf(county) is { } only)
        {
            return (only, WorkPlaceBasis.County);
        }

        return (null, WorkPlaceBasis.None);
    }
}
