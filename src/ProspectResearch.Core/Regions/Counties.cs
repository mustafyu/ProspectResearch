namespace ProspectResearch.Core.Regions;

/// <summary>
/// Norway's 15 counties (fylker, from 2024) by their 2-digit number, the number Brønnøysund uses and that
/// starts every municipality number ("1563" Sunndal → county "15" Møre og Romsdal). Used to name a county
/// in texts like "ingen avdeling i Møre og Romsdal", and to check a county the user types.
/// </summary>
public static class Counties
{
    private static readonly Dictionary<string, string> NameByNumber = new()
    {
        ["03"] = "Oslo",
        ["11"] = "Rogaland",
        ["15"] = "Møre og Romsdal",
        ["18"] = "Nordland",
        ["31"] = "Østfold",
        ["32"] = "Akershus",
        ["33"] = "Buskerud",
        ["34"] = "Innlandet",
        ["39"] = "Vestfold",
        ["40"] = "Telemark",
        ["42"] = "Agder",
        ["46"] = "Vestland",
        ["50"] = "Trøndelag",
        ["55"] = "Troms",
        ["56"] = "Finnmark",
    };

    /// <summary>All county numbers, in number order.</summary>
    public static IReadOnlyList<string> Numbers { get; } = NameByNumber.Keys.Order().ToList();

    /// <summary>The county's name, e.g. "15" → "Møre og Romsdal". Null for a number that isn't a county.</summary>
    public static string? NameOf(string? countyNumber)
    {
        return countyNumber != null && NameByNumber.TryGetValue(countyNumber, out var name) ? name : null;
    }

    /// <summary>
    /// The county number for a county name, in any letter case: "MØRE OG ROMSDAL" → "15" (NAV writes them
    /// in capitals). Null for a name that isn't one of today's counties (e.g. "VIKEN" from before 2024).
    /// </summary>
    public static string? NumberOf(string? countyName)
    {
        if (string.IsNullOrWhiteSpace(countyName))
        {
            return null;
        }

        var name = countyName.Trim();
        // FirstOrDefault gives a (key, value) pair; when nothing matches it's the empty pair, whose key is null.
        return NameByNumber.FirstOrDefault(pair => string.Equals(pair.Value, name, StringComparison.OrdinalIgnoreCase)).Key;
    }

    /// <summary>
    /// The only municipality of a county that is a single municipality: Oslo ("03") is both a county and the
    /// municipality "0301". Null for every other county. (E7d: then "county Oslo" already says where the work is.)
    /// </summary>
    public static string? OnlyMunicipalityOf(string? countyNumber)
    {
        return countyNumber == "03" ? "0301" : null;
    }

    /// <summary>
    /// The county a municipality number belongs to: its first 2 digits, e.g. "3303" Kongsberg → "33".
    /// Null if it isn't a 4-digit number of one of today's counties (e.g. Svalbard, or an address abroad).
    /// </summary>
    public static string? OfMunicipality(string? municipalityNumber)
    {
        if (municipalityNumber is not { Length: 4 } || !municipalityNumber.All(char.IsAsciiDigit))
        {
            return null;
        }

        var county = municipalityNumber[..2];
        return NameByNumber.ContainsKey(county) ? county : null;
    }
}
