using System.Globalization;
using ProspectResearch.Core.Organisations;
using ProspectResearch.Core.Regions;

namespace ProspectResearch.Core.Overview;

/// <summary>
/// The "Ny i området" tag (see PRODUCT_DIRECTION.md): an award winner from far away has no local base, so it
/// probably needs local equipment and site setup. A plain rule, no AI. All three must be true:
/// 1. the winner is a contractor (main industry code 41, 42 or 43), so equipment suppliers that win lots on
///    the same notice don't get it;
/// 2. its registered address is in another county than the work;
/// 3. it has no sub-unit (branch) in the work's county (big contractors from Oslo often have local branches).
/// </summary>
public static class NewInAreaRule
{
    /// <summary>
    /// The reason for the tag, as a fact line with its source, e.g. "Hovedkontor i Kongsberg (Buskerud),
    /// ingen avdeling i Oslo (Brønnøysund)". Null when the tag doesn't apply, or can't be decided (the work's
    /// county isn't known, or the winner wasn't found in Brønnøysund).
    /// </summary>
    /// <param name="workCounty">The county of the work, as a 2-digit number.</param>
    /// <param name="winner">What Brønnøysund says about the winner (null if not looked up yet).</param>
    public static string? Reason(string? workCounty, Organisation? winner)
    {
        if (workCounty == null || winner is not { Found: true, IsContractor: true } || winner.CountyNumber == null)
        {
            return null;
        }

        if (winner.CountyNumber == workCounty || winner.HasSubUnitIn(workCounty))
        {
            return null;
        }

        var place = winner.IsSubUnit ? "Avdeling" : "Hovedkontor";
        return $"{place} i {Town(winner.MunicipalityName)} ({Counties.NameOf(winner.CountyNumber)}), "
            + $"ingen avdeling i {Counties.NameOf(workCounty)} (Brønnøysund)";
    }

    /// <summary>
    /// Brønnøysund writes municipality names in capitals ("NORDRE LAND"); this gives "Nordre Land".
    /// "og" stays small, as in "Nore og Uvdal".
    /// </summary>
    public static string Town(string? municipalityName)
    {
        if (string.IsNullOrWhiteSpace(municipalityName))
        {
            return "ukjent kommune";
        }

        // ToTitleCase only changes words that are in lower case, hence ToLower first.
        var norwegian = CultureInfo.GetCultureInfo("nb-NO");
        var titled = norwegian.TextInfo.ToTitleCase(municipalityName.Trim().ToLower(norwegian));
        return titled.Replace(" Og ", " og ");
    }
}
