using System.Text.Json.Serialization;

namespace ProspectResearch.Core.Doffin;

// These classes mirror the JSON that Doffin's Public API sends back (GET /public/v2/search), with only the
// fields we use. [JsonPropertyName("...")] links each property to its name in the JSON.
// DoffinClient fills them; DoffinNoticeMapper turns a DoffinNotice into our own TriggerEvent.
// Unlike TED, Doffin always sends each field in the same shape, so plain typed properties work. Lists are
// nullable ("?") because Doffin sometimes sends null instead of an empty list.

/// <summary>One page of search results.</summary>
public class DoffinSearchResponse
{
    // How many notices match the whole search (all pages together). Doffin only lets us page through the
    // first 1,000 of them (see DoffinClient.MaxHitsPerQuery).
    [JsonPropertyName("numHitsTotal")]
    public int NumHitsTotal { get; set; }

    [JsonPropertyName("hits")]
    public List<DoffinNotice>? Hits { get; set; }
}

/// <summary>One Doffin notice: a call for tenders, a contract award, an advisory notice, ...</summary>
public class DoffinNotice
{
    // Doffin's ID, e.g. "2025-118795". Also part of its web address.
    [JsonPropertyName("id")]
    public string? Id { get; set; }

    // "ANNOUNCEMENT_OF_COMPETITION" (call for tenders), "ANNOUNCEMENT_OF_CONCLUSION_OF_CONTRACT" (award), ...
    [JsonPropertyName("type")]
    public string? Type { get; set; }

    // The title, in Norwegian, as the buyer wrote it.
    [JsonPropertyName("heading")]
    public string? Heading { get; set; }

    // The buyers (usually one). Their org numbers come in any format ("940 101 808").
    [JsonPropertyName("buyer")]
    public List<DoffinOrganisation>? Buyers { get; set; }

    // Where the work is done: place codes (NUTS) like "NO072", or "anyw" (anywhere).
    [JsonPropertyName("locationId")]
    public List<string>? PlaceCodes { get; set; }

    // The value: for tenders the buyer's estimate, for awards the contract value. Missing on many notices.
    [JsonPropertyName("estimatedValue")]
    public DoffinValue? EstimatedValue { get; set; }

    // The day Doffin published it: "2025-12-03".
    [JsonPropertyName("publicationDate")]
    public string? PublicationDate { get; set; }

    // When the buyer sent it in, with time and zone: "2025-12-01T14:37:03Z". Searches filter on this.
    [JsonPropertyName("issueDate")]
    public string? IssueDate { get; set; }

    // Tenders: the bid deadline, in UTC: "2026-01-05T11:00:58Z". Null if not given.
    [JsonPropertyName("deadline")]
    public string? Deadline { get; set; }

    // The CPV codes, main code first, then the others (Doffin adds the general parent codes too), e.g.
    // ["45231600", "45000000", "45232300"]. E7b: the kind of work, see Relevance/TenderRules.
    [JsonPropertyName("cpvCodes")]
    public List<string>? CpvCodes { get; set; }

    // The buyer's description of the procurement, in Norwegian. Can hold a contact person's details:
    // DescriptionText.Shorten removes e-mail addresses and phone numbers before it's saved.
    [JsonPropertyName("description")]
    public string? Description { get; set; }

    // The parts (lots) of the procurement. For awards, each lot names its winners.
    [JsonPropertyName("lots")]
    public List<DoffinLot>? Lots { get; set; }
}

/// <summary>A buyer or a winner: a name and an org number (either can be missing).</summary>
public class DoffinOrganisation
{
    [JsonPropertyName("name")]
    public string? Name { get; set; }

    [JsonPropertyName("organizationId")]
    public string? OrganizationId { get; set; }
}

/// <summary>An amount and its currency, e.g. 5,280,000 NOK.</summary>
public class DoffinValue
{
    [JsonPropertyName("amount")]
    public decimal? Amount { get; set; }

    [JsonPropertyName("currencyCode")]
    public string? CurrencyCode { get; set; }
}

/// <summary>One part (lot) of a procurement.</summary>
public class DoffinLot
{
    // Who won this lot. Empty for tenders, and for lots nobody won. (Checked 2026-11-05 against TED's award
    // files: Doffin lists the real winners, not every bidder like TED's search does.)
    [JsonPropertyName("winner")]
    public List<DoffinOrganisation>? Winners { get; set; }
}
