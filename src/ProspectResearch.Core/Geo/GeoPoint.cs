namespace ProspectResearch.Core.Geo;

/// <summary>
/// A point on the map in degrees (Kartverket's EPSG:4258, which is GPS coordinates to within a metre), and
/// the straight-line distance between two points. We show straight-line distances, clearly labelled
/// "luftlinje" (decided 2026-11-03); road distance (fjords, ferries) may come later.
/// </summary>
public record GeoPoint(double Latitude, double Longitude)
{
    private const double EarthRadiusKm = 6371.0;

    /// <summary>
    /// The straight-line distance in km, over the earth's surface (the "haversine" formula: it treats the
    /// earth as a ball, which is accurate to well under 1 % for distances inside Norway).
    /// </summary>
    public double DistanceKmTo(GeoPoint other)
    {
        static double Radians(double degrees) => degrees * Math.PI / 180;

        var dLat = Radians(other.Latitude - Latitude);
        var dLon = Radians(other.Longitude - Longitude);
        var a = Math.Pow(Math.Sin(dLat / 2), 2)
              + Math.Cos(Radians(Latitude)) * Math.Cos(Radians(other.Latitude)) * Math.Pow(Math.Sin(dLon / 2), 2);
        return 2 * EarthRadiusKm * Math.Asin(Math.Sqrt(a));
    }
}
