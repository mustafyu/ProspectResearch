namespace ProspectResearch.Core.Geo;

/// <summary>
/// A point inside one municipality, from Kartverket: one row in the "MunicipalityPoints" table (about 357).
/// Distances are measured from these (the work's municipality, a company's municipality), so they're only
/// fetched once (MunicipalityPointUpdater) and read from the database by every search.
/// </summary>
public class MunicipalityPoint
{
    /// <summary>The 4-digit municipality number (the key), e.g. "1506" (Molde).</summary>
    public string Number { get; set; } = "";

    /// <summary>The municipality's Norwegian name, e.g. "Molde".</summary>
    public string Name { get; set; } = "";

    public double Latitude { get; set; }
    public double Longitude { get; set; }

    /// <summary>The point as a GeoPoint.</summary>
    public GeoPoint Point => new(Latitude, Longitude);
}
