using System.Text.Json.Serialization;

namespace ProspectResearch.Core.Brreg;

// These classes mirror the JSON from Regnskapsregisteret (/regnskapsregisteret/regnskap/{orgnumber}).
// The answer is a list with one entry per year (usually the last three), and sometimes both the
// company's own accounts (SELSKAP) and its group's accounts (KONSERN). We only map the fields we use.

internal class BrregAccounts
{
    // "SELSKAP" (the company's own accounts) or "KONSERN" (the whole group's accounts).
    [JsonPropertyName("regnskapstype")]
    public string Type { get; set; } = "";

    [JsonPropertyName("regnskapsperiode")]
    public BrregAccountsPeriod? Period { get; set; }

    [JsonPropertyName("resultatregnskapResultat")]
    public BrregIncomeStatement? IncomeStatement { get; set; }
}

internal class BrregAccountsPeriod
{
    // The last day of the accounting year, e.g. 2025-12-31.
    [JsonPropertyName("tilDato")]
    public DateOnly? To { get; set; }
}

internal class BrregIncomeStatement
{
    // Profit after tax (årsresultat). "decimal" is a number type made for money: it has no rounding surprises.
    [JsonPropertyName("aarsresultat")]
    public decimal? Profit { get; set; }

    [JsonPropertyName("driftsresultat")]
    public BrregOperatingResult? OperatingResult { get; set; }
}

internal class BrregOperatingResult
{
    [JsonPropertyName("driftsinntekter")]
    public BrregOperatingIncome? Income { get; set; }
}

internal class BrregOperatingIncome
{
    // Total revenue for the year (sum driftsinntekter).
    [JsonPropertyName("sumDriftsinntekter")]
    public decimal? TotalRevenue { get; set; }
}
