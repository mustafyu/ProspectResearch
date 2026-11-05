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
