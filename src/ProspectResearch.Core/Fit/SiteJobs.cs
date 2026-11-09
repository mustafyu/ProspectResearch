namespace ProspectResearch.Core.Fit;

/// <summary>
/// Which job ads are for work on a building site (E7e): only those say a contractor needs hands, and maybe
/// equipment. Office, sales and other jobs at a contractor are left out. By the ad's STYRK08 occupation code
/// (NAV's categoryList, saved as TriggerEvent.OccupationCode):
///   7xxx  craft and related trades (carpenters, bricklayers, roofers, painters, electricians, plumbers)
///   83xx  drivers and mobile plant operators (machine operators, crane drivers)
///   93xx  labourers in mining, construction and manufacturing
///   1323  managers of construction (site managers)          3123  construction supervisors (foremen)
/// An ad without a code (collected before E7e) counts as on site: shown until it's fetched again.
/// FIRST GUESSES (2026-11-08), like the industry lists in WorkTypes.
/// </summary>
public static class SiteJobs
{
    // Codes that start with one of these, or are one of the single codes below.
    private static readonly string[] Prefixes = ["7", "83", "93"];
    private static readonly HashSet<string> SingleCodes = ["1323", "3123"];

    /// <summary>True if a job with this STYRK08 code is on a building site (or the code isn't known).</summary>
    public static bool IsOnSite(string? occupationCode)
    {
        if (string.IsNullOrWhiteSpace(occupationCode))
        {
            return true;
        }
        var code = occupationCode.Trim();
        return SingleCodes.Contains(code) || Prefixes.Any(code.StartsWith);
    }
}
