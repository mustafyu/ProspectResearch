using System.Text.Json.Serialization;

namespace ProspectResearch.Core.Brreg;

// These classes mirror the JSON that Brønnøysund sends back, field by field.
// [JsonPropertyName("...")] links each property to its Norwegian name in the JSON.
//
// They are "internal": only code inside Core can see them.
// The rest of the app never sees Brønnøysund's format, only our own Company class.

internal class BrregSearchResponse
{
    // Missing from the JSON when the search finds nothing, so it can be null (the "?").
    [JsonPropertyName("_embedded")]
    public BrregEmbedded? Embedded { get; set; }

    // Which page this is, and how many there are (for searches that need more than one page).
    [JsonPropertyName("page")]
    public BrregPage? Page { get; set; }
}

internal class BrregEmbedded
{
    [JsonPropertyName("enheter")]
    public List<BrregUnit> Units { get; set; } = new();
}

internal class BrregUnit
{
    [JsonPropertyName("organisasjonsnummer")]
    public string OrgNumber { get; set; } = "";

    [JsonPropertyName("navn")]
    public string Name { get; set; } = "";

    // Some companies haven't registered an employee count, so it can be null.
    [JsonPropertyName("antallAnsatte")]
    public int? EmployeeCount { get; set; }

    [JsonPropertyName("naeringskode1")]
    public BrregIndustryCode? IndustryCode { get; set; }

    [JsonPropertyName("forretningsadresse")]
    public BrregAddress? BusinessAddress { get; set; }

    // Company website, e.g. "www.abcbygg.no". Missing for many companies.
    [JsonPropertyName("hjemmeside")]
    public string? Website { get; set; }

    // Founding date, sent as text like "2005-03-14". .NET turns it into a DateOnly for us.
    [JsonPropertyName("stiftelsesdato")]
    public DateOnly? FoundedDate { get; set; }

    // The kind of organisation, e.g. "AS" (aksjeselskap) or "KOMM" (kommune).
    [JsonPropertyName("organisasjonsform")]
    public BrregOrganisationForm? OrganisationForm { get; set; }

    // Bankrupt, being wound up, or being wound up by force (true/false; missing on sub-units).
    [JsonPropertyName("konkurs")]
    public bool IsBankrupt { get; set; }

    [JsonPropertyName("underAvvikling")]
    public bool IsBeingWoundUp { get; set; }

    [JsonPropertyName("underTvangsavviklingEllerTvangsopplosning")]
    public bool IsBeingWoundUpByForce { get; set; }

    // Sub-units (underenheter) only: where the branch is, and the org number of its main unit.
    [JsonPropertyName("beliggenhetsadresse")]
    public BrregAddress? LocationAddress { get; set; }

    [JsonPropertyName("overordnetEnhet")]
    public string? ParentOrgNumber { get; set; }

    // The day it was registered in Enhetsregisteret, e.g. "2026-10-29": when a company is new.
    [JsonPropertyName("registreringsdatoEnhetsregisteret")]
    public DateOnly? RegisteredOn { get; set; }
}

internal class BrregOrganisationForm
{
    [JsonPropertyName("kode")]
    public string Code { get; set; } = "";
}

// ---- Sub-units of a company (/underenheter?overordnetEnhet={orgnumber}) ----
// One page of a company's sub-units (branches), with paging information.

internal class BrregSubUnitsResponse
{
    [JsonPropertyName("_embedded")]
    public BrregSubUnitsEmbedded? Embedded { get; set; }

    [JsonPropertyName("page")]
    public BrregPage? Page { get; set; }
}

internal class BrregSubUnitsEmbedded
{
    [JsonPropertyName("underenheter")]
    public List<BrregUnit> SubUnits { get; set; } = new();
}

internal class BrregPage
{
    // Which page this is (0 = the first) and how many pages there are.
    [JsonPropertyName("number")]
    public int Number { get; set; }

    [JsonPropertyName("totalPages")]
    public int TotalPages { get; set; }
}

internal class BrregIndustryCode
{
    [JsonPropertyName("kode")]
    public string Code { get; set; } = "";

    // Norwegian text for the code, e.g. "Oppføring av bygninger".
    [JsonPropertyName("beskrivelse")]
    public string Description { get; set; } = "";
}

internal class BrregAddress
{
    // The street address can be several lines, so it comes as a list.
    [JsonPropertyName("adresse")]
    public List<string> Lines { get; set; } = new();

    [JsonPropertyName("postnummer")]
    public string PostalCode { get; set; } = "";

    [JsonPropertyName("poststed")]
    public string PostalPlace { get; set; } = "";

    [JsonPropertyName("kommune")]
    public string Municipality { get; set; } = "";

    // The municipality's 4-digit number, e.g. "3303" (Kongsberg). Missing for addresses abroad.
    [JsonPropertyName("kommunenummer")]
    public string? MunicipalityNumber { get; set; }
}

// ---- Roles API (/enheter/{orgnumber}/roller) ----
// Roles come in groups, e.g. "Daglig leder" (DAGL) or "Styre" (STYR, the board).
// Each group has a type and a list of roles; each role has its own type too.
// Example: the group STYR contains the role LEDE (styrets leder) and the roles MEDL (board members).

internal class BrregRolesResponse
{
    [JsonPropertyName("rollegrupper")]
    public List<BrregRoleGroup> RoleGroups { get; set; } = new();
}

internal class BrregRoleGroup
{
    [JsonPropertyName("type")]
    public BrregRoleType Type { get; set; } = new();

    // When this group was last changed in the register, e.g. a new CEO registered.
    [JsonPropertyName("sistEndret")]
    public DateOnly? LastChanged { get; set; }

    [JsonPropertyName("roller")]
    public List<BrregRole> Roles { get; set; } = new();
}

internal class BrregRoleType
{
    // Short code for the role, e.g. "DAGL" for daglig leder (CEO), "LEDE" for styrets leder.
    [JsonPropertyName("kode")]
    public string Code { get; set; } = "";

    // Norwegian text for the role, e.g. "Daglig leder" or "Styrets leder".
    [JsonPropertyName("beskrivelse")]
    public string Description { get; set; } = "";
}

internal class BrregRole
{
    // Which role this is, e.g. LEDE inside the STYR group.
    [JsonPropertyName("type")]
    public BrregRoleType Type { get; set; } = new();

    // True if the person no longer has this role.
    [JsonPropertyName("avregistrert")]
    public bool Deregistered { get; set; }

    // True if the person has stepped down from the role (fratrådt).
    [JsonPropertyName("fratraadt")]
    public bool? Resigned { get; set; }

    // Null when the role is held by a company instead of a person.
    [JsonPropertyName("person")]
    public BrregPerson? Person { get; set; }
}

// Only the name is read. Brønnøysund also sends the person's birth date: on purpose it has no property
// here, so it can never be stored.
internal class BrregPerson
{
    [JsonPropertyName("navn")]
    public BrregPersonName Name { get; set; } = new();
}

// ---- Role change feed (/oppdateringer/roller) ----
// One line per organisation whose roles changed (any role, any industry): about 3,000 a day.

internal class BrregRoleChange
{
    [JsonPropertyName("id")]
    public string? Id { get; set; }

    // When the change was registered: "2026-11-04T01:30:20.305Z".
    [JsonPropertyName("time")]
    public DateTimeOffset Time { get; set; }

    [JsonPropertyName("data")]
    public BrregRoleChangeData? Data { get; set; }
}

internal class BrregRoleChangeData
{
    [JsonPropertyName("organisasjonsnummer")]
    public string? OrgNumber { get; set; }
}

internal class BrregPersonName
{
    [JsonPropertyName("fornavn")]
    public string FirstName { get; set; } = "";

    [JsonPropertyName("mellomnavn")]
    public string MiddleName { get; set; } = "";

    [JsonPropertyName("etternavn")]
    public string LastName { get; set; } = "";
}

// ---- Municipalities API (/kommuner) ----
// A list of every Norwegian municipality with its number and name.

internal class BrregMunicipalitiesResponse
{
    [JsonPropertyName("_embedded")]
    public BrregMunicipalitiesEmbedded? Embedded { get; set; }
}

internal class BrregMunicipalitiesEmbedded
{
    [JsonPropertyName("kommuner")]
    public List<BrregMunicipality> Municipalities { get; set; } = new();
}

internal class BrregMunicipality
{
    [JsonPropertyName("nummer")]
    public string Number { get; set; } = "";

    [JsonPropertyName("navn")]
    public string Name { get; set; } = "";
}
