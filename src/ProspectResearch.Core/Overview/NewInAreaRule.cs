using System.Globalization;
using ProspectResearch.Core.Geo;
using ProspectResearch.Core.Organisations;
using ProspectResearch.Core.Regions;

namespace ProspectResearch.Core.Overview;

/// <summary>
/// The "Ny i området" tag (see PRODUCT_DIRECTION.md): an award winner from far away has no local base, so it
/// probably needs local equipment and site setup. A plain rule, no AI. The winner must be a contractor (main
/// industry code 41, 42 or 43), so equipment suppliers that win lots on the same notice don't get it. Then:
/// - By distance (decided 2026-11-05, option A), when the work's municipality is known: the winner's
///   registered address is more than FarKm away in a straight line, and none of its branches is within FarKm.
///   This replaced the county test, which tagged neighbours like Lillestrøm → Oslo.
/// - Only the county known (most tenders and contracts): registered in another county, no branch in it, and
///   more than FarKm from the NEAREST municipality in that county (so Bærum → Oslo, about 10 km, isn't new).
///   Without any municipality points (not fetched yet) it's the county test alone.
/// </summary>
public static class NewInAreaRule
{
    /// <summary>How far (km, straight line) a winner's address and branches must be from the work. A first guess.</summary>
    public const double FarKm = 100;

    /// <summary>
    /// The reason for the tag, as a fact line with its source, e.g. "Hovedkontor i Bergen, ca. 240 km unna i
    /// luftlinje; ingen avdeling innen 100 km (Brønnøysund)". Null when the tag doesn't apply, or can't be
    /// decided (the work's place isn't known, or the winner wasn't found in Brønnøysund).
    /// </summary>
    /// <param name="workCounty">The county of the work, as a 2-digit number.</param>
    /// <param name="workPoint">A point in the work's municipality, or null if only the county is known.</param>
    /// <param name="winner">What Brønnøysund says about the winner (null if not looked up yet).</param>
    /// <param name="points">Municipality points by number (for the winner's address and branches).</param>
    public static string? Reason(string? workCounty, GeoPoint? workPoint, Organisation? winner,
        IReadOnlyDictionary<string, MunicipalityPoint> points)
    {
        if (workCounty == null || winner is not { Found: true, IsContractor: true } || winner.CountyNumber == null)
        {
            return null;
        }

        var place = winner.IsSubUnit ? "Avdeling" : "Hovedkontor";
        var home = winner.MunicipalityNumber != null ? points.GetValueOrDefault(winner.MunicipalityNumber) : null;

        // By distance, when both places are known.
        if (workPoint != null && home != null)
        {
            var distance = home.Point.DistanceKmTo(workPoint);
            if (distance <= FarKm || HasBranchNear(winner, workPoint, workCounty, points))
            {
                return null;
            }
            return $"{place} i {Town(winner.MunicipalityName)}, ca. {Math.Round(distance / 10) * 10:0} km unna i luftlinje; "
                + $"ingen avdeling innen {FarKm:0} km (Brønnøysund)";
        }

        // Only the county is known.
        if (winner.CountyNumber == workCounty || winner.HasSubUnitIn(workCounty))
        {
            return null;
        }

        // By distance to the county: from the winner's address to the nearest municipality in the work's county.
        // Leans towards no tag at county borders (Bærum → Oslo is about 10 km), where the work could be close.
        var countyPoints = points.Values.Where(p => Counties.OfMunicipality(p.Number) == workCounty).ToList();
        if (home != null && countyPoints.Count > 0)
        {
            var nearest = countyPoints.Min(p => home.Point.DistanceKmTo(p.Point));
            if (nearest <= FarKm)
            {
                return null;
            }
            return $"{place} i {Town(winner.MunicipalityName)}, over {FarKm:0} km fra {Counties.NameOf(workCounty)} i luftlinje; "
                + "ingen avdeling i fylket (Brønnøysund)";
        }

        // No points at all (not fetched yet): by county only.
        return $"{place} i {Town(winner.MunicipalityName)} ({Counties.NameOf(winner.CountyNumber)}), "
            + $"ingen avdeling i {Counties.NameOf(workCounty)} (Brønnøysund)";
    }

    // A branch within FarKm of the work. Companies looked up before branch municipalities were stored only
    // have branch counties: a branch in the work's county then counts as near (no tag rather than a wrong one).
    private static bool HasBranchNear(Organisation winner, GeoPoint workPoint, string workCounty, IReadOnlyDictionary<string, MunicipalityPoint> points)
    {
        var branches = winner.SubUnitMunicipalities.Split(',', StringSplitOptions.RemoveEmptyEntries);
        if (branches.Length == 0)
        {
            return winner.HasSubUnitIn(workCounty);
        }

        return branches.Any(municipality => points.TryGetValue(municipality, out var branch) && branch.Point.DistanceKmTo(workPoint) <= FarKm);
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
