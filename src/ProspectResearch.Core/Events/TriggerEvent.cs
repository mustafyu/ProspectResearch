namespace ProspectResearch.Core.Events;

/// <summary>
/// One thing that happened, from one source: a tender, a contract won, a building permit, a job ad, a new leader.
/// The collector saves these in the "TriggerEvents" table in the background; a search later only filters them
/// (see PRODUCT_DIRECTION.md, "Core idea: events, not points"). EventStore saves and reads them.
/// Every fact keeps where it came from (Source + SourceUrl) and when it was published, so the website can show
/// "source + date" next to it. Unknown values are null, never guessed.
/// </summary>
public class TriggerEvent
{
    // The database's own row number.
    public long Id { get; set; }

    // ---- Where it comes from (these three together identify an event: the collector never saves it twice) ----

    // Which source: DataSources.Ted, DataSources.Doffin, ...
    public string Source { get; set; } = "";

    // The source's own ID for the notice or ad, e.g. TED "723841-2025" or a Doffin ID.
    public string SourceId { get; set; } = "";

    // An award with several winners gives one event per winner. This tells them apart: the winner's
    // org number (or name, if it has none). Empty for events without a contractor, like an open tender.
    // EventStore fills it in; callers don't set it.
    public string ContractorKey { get; set; } = "";

    // A link to the notice itself, for the website's "Sjekk" link.
    public string SourceUrl { get; set; } = "";

    // ---- What happened ----

    public EventType Type { get; set; }

    // The notice's title, as the source writes it.
    public string Title { get; set; } = "";

    // When the source published it. The "recent event" window and the sorting use this.
    public DateOnly PublishedOn { get; set; }

    // Tenders: the last day to send a bid. Null if the source doesn't say (or for other event types).
    public DateOnly? Deadline { get; set; }

    // Estimated or contract value in NOK, if the source gives one (often an estimate).
    public decimal? ValueNok { get; set; }

    // ---- Who ----

    // The buyer (byggherre / oppdragsgiver), e.g. "Sunndal kommune".
    public string BuyerName { get; set; } = "";
    public string? BuyerOrgNumber { get; set; }

    // The contractor: the winner of an award, the employer of a job ad. Null for open tenders.
    public string? ContractorName { get; set; }
    public string? ContractorOrgNumber { get; set; }

    // ---- What kind of work (tenders and contracts; E7b) ----
    // Relevance/TenderRules works out the kind of work from these each time an event is read.

    // The notice's CPV codes, main code first, comma separated: "45231600,45000000,45232300". Null if the
    // source gave none (and for job ads, new companies and new leaders).
    public string? CpvCodes { get; set; }

    // The start of the notice's description (Relevance/DescriptionText: about 600 characters, e-mail addresses
    // and phone numbers removed). Norwegian from Doffin, English from TED. Null if there's none.
    public string? Description { get; set; }

    // True or false when the source says whether it's a framework agreement (TED does, per lot); null when it
    // doesn't say (Doffin). TenderRules also looks for "rammeavtale" in the title and description.
    public bool? IsFrameworkAgreement { get; set; }

    // ---- What kind of job (job ads; E7e) ----

    // The job's occupation as NAV's STYRK08 code, e.g. "7115" (carpenter) or "2261" (dentist). Only the code,
    // never the ad's text. Null for other events, and for ads collected before E7e.
    public string? OccupationCode { get; set; }

    // ---- Where ----

    // The county (fylke) as Brønnøysund's 2-digit number, e.g. "15" = Møre og Romsdal. Null if not known.
    public string? CountyNumber { get; set; }

    // The municipality (kommune) as its 4-digit number, e.g. "1563" = Sunndal. Null if not known: TED and
    // Doffin usually only give the county.
    public string? MunicipalityNumber { get; set; }

    // ---- When we saw it (UTC) ----

    // The first time the collector found it. Never changes afterwards.
    public DateTime FirstSeenAt { get; set; }

    // The last time the collector found it at the source (a notice can be changed, e.g. a new deadline).
    public DateTime LastSeenAt { get; set; }
}
