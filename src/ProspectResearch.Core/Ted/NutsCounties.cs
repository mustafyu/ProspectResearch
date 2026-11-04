namespace ProspectResearch.Core.Ted;

/// <summary>
/// Translates the EU's place codes (NUTS) that TED uses into Norwegian county (fylke) numbers.
/// TED says where a job is done ("place of performance") and where the buyer is with codes like "NO0A3";
/// we store the county as Brønnøysund's 2-digit number ("15" = Møre og Romsdal), like the rest of the app.
/// The table is NUTS 2024 (today's 15 counties), checked in phase 1 against each code's biggest buyers
/// (see docs/DATA_SOURCES.md).
/// </summary>
public static class NutsCounties
{
    // NUTS code → county number. Only the most detailed level (5 characters) names one county.
    private static readonly Dictionary<string, string> CountyByNutsCode = new()
    {
        ["NO081"] = "03", // Oslo
        ["NO0A1"] = "11", // Rogaland
        ["NO0A3"] = "15", // Møre og Romsdal
        ["NO071"] = "18", // Nordland
        ["NO083"] = "31", // Østfold
        ["NO084"] = "32", // Akershus
        ["NO085"] = "33", // Buskerud
        ["NO020"] = "34", // Innlandet
        ["NO093"] = "39", // Vestfold
        ["NO094"] = "40", // Telemark
        ["NO092"] = "42", // Agder
        ["NO0A2"] = "46", // Vestland
        ["NO060"] = "50", // Trøndelag
        ["NO072"] = "55", // Troms
        ["NO073"] = "56", // Finnmark

        // Deliberately missing: the NUTS 2021 codes from before the 2024 county split, which still appear in
        // older notices: NO082 (Viken), NO091 (Vestfold og Telemark) and NO074 (Troms og Finnmark). Each one
        // covers several of today's counties, so we can't tell which one is meant; they give null ("ikke kjent").
    };

    /// <summary>
    /// The county number for one NUTS code, e.g. "NO0A3" → "15". Null for anything that isn't one of today's
    /// counties: the whole country ("NOR"), "anywhere" ("anyw"), the old merged counties, or another country.
    /// </summary>
    public static string? CountyFor(string? nutsCode)
    {
        if (string.IsNullOrWhiteSpace(nutsCode))
        {
            return null;
        }

        // TryGetValue looks the code up without throwing an error when it's missing.
        return CountyByNutsCode.TryGetValue(nutsCode.Trim().ToUpperInvariant(), out var county) ? county : null;
    }
}
