using System.Text.Json.Serialization;

namespace ProspectResearch.Core;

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
}

internal class BrregIndustryCode
{
    [JsonPropertyName("kode")]
    public string Code { get; set; } = "";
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
}
