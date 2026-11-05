using ProspectResearch.Core.Overview;

namespace ProspectResearch.Core.Fit;

/// <summary>Whether an event is in a customer's delivery area, and how far it is from the nearest depot.</summary>
/// <param name="Inside">True if it's in the area.</param>
/// <param name="Known">False when nobody knows where the work is (no municipality and no county).</param>
/// <param name="DistanceKm">Straight-line km from the nearest depot, or null if only the county is known.</param>
/// <param name="NearestDepot">That depot (null if the distance isn't known).</param>
public record AreaResult(bool Inside, bool Known, double? DistanceKm, Depot? NearestDepot);

/// <summary>
/// The customer's delivery area (E6b): depots plus a radius in km (straight line, labelled "luftlinje"), or the
/// whole county of each depot. Most events only say the county, so:
/// - the work's municipality known (EventRow.WorkPoint): inside if within the radius of a depot (whole-county
///   mode: if in a depot's county); the distance is shown either way;
/// - only the county known: inside if it's a depot's county, shown with "avstand ikke kjent" (decided
///   2026-11-05: leaving them out would hide most tenders, which only give the county);
/// - nothing known: not inside, counted as "sted ikke kjent".
/// </summary>
public static class DeliveryArea
{
    /// <summary>Where one event is, compared with the customer's depots.</summary>
    public static AreaResult Check(EventRow row, CustomerProfile profile)
    {
        // The nearest depot, if we know a point for the work.
        // "(Depot, double)?" = a pair of a depot and its distance, or null when there's no point for the work.
        (Depot Depot, double Km)? nearest = row.WorkPoint == null
            ? null
            : profile.Depots
                .Select(depot => (Depot: depot, Km: depot.Point.DistanceKmTo(row.WorkPoint)))
                .MinBy(d => d.Km);
        var distance = nearest?.Km;
        var depot = nearest?.Depot;

        if (distance != null && profile.RadiusKm is { } radius)
        {
            return new AreaResult(distance <= radius, true, distance, depot);
        }

        if (row.CountyNumber != null)
        {
            // Whole-county mode, or only the county known: the depots' counties.
            return new AreaResult(profile.DepotCounties.Contains(row.CountyNumber), true, distance, depot);
        }

        return new AreaResult(false, false, null, null);
    }
}
