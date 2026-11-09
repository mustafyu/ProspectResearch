using ProspectResearch.Core.Organisations;

namespace ProspectResearch.Core.Fit;

/// <summary>
/// The "big contractor" rule (decided 2026-11-03, PRODUCT_DIRECTION.md): big contractors have framework
/// agreements with the big rental chains, so they're hidden by default. A contractor is big when it's on a
/// fixed list of names (the groups and their subsidiaries), OR has more than 200 employees, OR more than
/// NOK 500 M in revenue. Revenue is included because employee counts in Brønnøysund are unreliable.
/// </summary>
public static class BigContractors
{
    /// <summary>More employees than this = big.</summary>
    public const int EmployeeLimit = 200;

    /// <summary>More revenue (NOK) than this = big.</summary>
    public const long RevenueLimitNok = 500_000_000;

    // The big groups, by how their companies' names start in Brønnøysund (in capitals). A prefix ends with
    // a space so "NCC " doesn't match a company called "NCCO". Extend the list when a tester names one.
    private static readonly string[] NamePrefixes =
    [
        "AF GRUPPEN ", "AF BYGG ", "AF ANLEGG ", "AF DECOM ", "AF ENERGI ",
        "VEIDEKKE ", "SKANSKA ", "NCC ", "BACKE ", "BETONMAST ",
        "HENT ", "IMPLENIA ", "PEAB ", "KRUSE SMITH ", "STRABAG ",
        // The big technical installers (E7d, 2026-11-08; Brønnøysund: Bravida Norge 3,375 employees, GK Norge 1,845,
        // Caverion Norge 1,821, Assemblin AS 670). GK only by its group companies' names: "GK " alone would also
        // match small firms whose names start with GK.
        "BRAVIDA ", "CAVERION ", "ASSEMBLIN ",
        "GK NORGE ", "GK INNEKLIMA ", "GK ELEKTRO ", "GK RØR ", "GK SIKKERHET ",
    ];

    /// <summary>
    /// Why the organisation counts as a big contractor, e.g. "over 200 ansatte (Brønnøysund)", or null if it
    /// doesn't (or nothing is known about it).
    /// </summary>
    public static string? Reason(Organisation? organisation)
    {
        if (organisation is not { Found: true })
        {
            return null;
        }

        var name = (organisation.Name ?? "").ToUpperInvariant() + " ";
        if (NamePrefixes.Any(name.StartsWith))
        {
            return "en av de store entreprenørene";
        }

        if (organisation.EmployeeCount > EmployeeLimit)
        {
            return $"over {EmployeeLimit} ansatte (Brønnøysund)";
        }

        if (organisation.RevenueNok > RevenueLimitNok)
        {
            return $"omsetning over NOK {RevenueLimitNok / 1_000_000} M ({organisation.RevenueYear}, Regnskapsregisteret)";
        }

        return null;
    }
}
