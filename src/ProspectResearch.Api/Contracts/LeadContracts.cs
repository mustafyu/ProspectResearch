namespace ProspectResearch.Api.Contracts;

// The JSON shapes of the new search (POST /api/leads, E6c): the customer's setup in, the leads out.
// Mirrored in web/src/lib/api.ts: change both together. Kinds of things (event types, risk levels, ...)
// are sent as camelCase codes ("openTender", "green") that the website translates; facts with a source
// (risk reason, "Ny i området") are Norwegian sentences from Core, shown as they are.

/// <summary>
/// What the website sends: what the firm rents (codes: lifts, siteHuts, scaffolding, dehumidifiers, toilets,
/// lightingTowers), its depot addresses (found with Kartverket), the radius in km (null = the whole county of
/// each depot), whether to show the big contractors, and whether to show job ads, new companies and new leaders
/// too (IncludeOpeners, off by default).
/// </summary>
public record LeadSearchRequest(List<string>? Rents, List<string>? Depots, int? RadiusKm, bool IncludeBigContractors = false,
    bool IncludeOpeners = false);

/// <summary>
/// The answer: the depots as Kartverket found them, the leads in order, what the filter hid (counted, and the
/// leads hidden for their kind of work, for "Vis skjulte"), and when each collection step last ran (so the
/// page can say how fresh the data is).
/// </summary>
public record LeadSearchResponse(
    DateOnly Today, List<DepotDto> Depots, List<LeadDto> Leads, List<HiddenDto> Hidden, List<LeadDto> HiddenLeads,
    List<CollectorRunDto> Collection);

/// <summary>
/// When one collection step last ran (Core's CollectorRun). Step is a code the website translates ("doffin",
/// "organisations", ...). SucceededAt (UTC) is when the data from that step is from; null = not yet.
/// </summary>
public record CollectorRunDto(string Step, DateTime? SucceededAt, bool IsRunning, bool LastRunFailed);

/// <summary>A depot as Kartverket found it, e.g. "Storgata 1, 6413 MOLDE" in "MOLDE".</summary>
public record DepotDto(string Name, string Municipality);

/// <summary>
/// One row: a project (an open tender) or a contractor. Category = "openTender", "contractWon",
/// "approvedProject" or "opener" (job ads, new companies, new leaders). The first event is the row's main one.
/// </summary>
/// Winners = for a contract won by several companies on one notice (a framework agreement), the winners'
/// names; the row is then the notice (Name = its title, no OrgNumber). Empty otherwise.
public record LeadDto(string Category, string Name, string? OrgNumber, RiskDto Risk, List<LeadEventDto> Events, List<string> Winners);

/// <summary>The risk flag: Level = "unknown", "green", "yellow" or "red"; Reason = the fact behind it, with its source.</summary>
public record RiskDto(string Level, string? Reason);

/// <summary>
/// One thing that happened. Type = "openTender", "contractWon", "approvedProject", "jobAd", "newLeader" or
/// "newCompany". Place = the work's municipality if known (PlaceBasis = "source", "buyer" or "company" says
/// where that comes from; "none" = only the county), DistanceKm = straight line from the nearest depot.
/// Work = the kind of work for tenders and contracts (null for job ads, new companies and new leaders).
/// WinnersOnNotice = for a contract won, how many companies won on the same notice (more than 1: ValueNok is the
/// whole framework agreement's value). PlaceBasis "county" = the county is one municipality (Oslo);
/// "buyersHeadOffice" = a national buyer whose notice only names its head office's county: place not known.
/// </summary>
public record LeadEventDto(
    string Type,
    string Title,
    DateOnly PublishedOn,
    DateOnly? Deadline,
    decimal? ValueNok,
    int WinnersOnNotice,
    string BuyerName,
    string? County,
    string? Place,
    string PlaceBasis,
    double? DistanceKm,
    string? Depot,
    string? NewInArea,
    WorkDto? Work,
    bool Unsure,
    List<SourceDto> Sources);

/// <summary>
/// The kind of work of a tender or contract (Core's TenderRules): Kind = "unclear", "building", "renovation",
/// "civilWorks", "demolition", "electricalLighting", "telecom", "services", "elevatorWork",
/// "subsidyCompetition", "supplyOrConsultancy", "roadOperation" or "equipmentHire"; Basis = "title", "cpv",
/// "description", "ai" or "none", and BasisValue the word or CPV code that decided it; IsFrameworkAgreement for
/// the "Rammeavtale" tag, IsEquipmentHire for "Leie av utstyr"; DecidedByAi when the AI's verdict decided
/// whether it's shown (Q5), with AiQuote the words from the notice it's based on.
/// (LeadEventDto.Unsure: shown, tagged "usikker".)
/// </summary>
public record WorkDto(string Kind, string Basis, string? BasisValue, bool IsFrameworkAgreement, bool IsEquipmentHire,
    bool DecidedByAi, string? AiQuote);

/// <summary>Where a fact comes from, with a link to check it.</summary>
public record SourceDto(string Source, string Url);

/// <summary>
/// What the fit filter hid: Reason = "outsideArea", "placeUnknown", "bankrupt", "bigContractor",
/// "workNotRented", "workKindNotRented", "jobNotOnSite" or "openersOff"; how many events and how many companies.
/// </summary>
public record HiddenDto(string Reason, int Events, int Companies);
