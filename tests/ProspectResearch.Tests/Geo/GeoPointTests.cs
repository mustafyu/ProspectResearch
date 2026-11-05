using ProspectResearch.Core.Geo;

namespace ProspectResearch.Tests.Geo;

/// <summary>Tests for GeoPoint's straight-line distance, with real places.</summary>
public class GeoPointTests
{
    [Fact]
    public void DistanceKmTo_OsloToBergen_IsAbout305Km()
    {
        var oslo = new GeoPoint(59.913, 10.739);
        var bergen = new GeoPoint(60.392, 5.324);

        Assert.InRange(oslo.DistanceKmTo(bergen), 300, 310);
        Assert.Equal(oslo.DistanceKmTo(bergen), bergen.DistanceKmTo(oslo), 6); // the same both ways
    }

    [Fact]
    public void DistanceKmTo_TheSamePlace_IsZero()
    {
        var molde = new GeoPoint(62.737, 7.159);

        Assert.Equal(0, molde.DistanceKmTo(molde), 6);
    }
}
