using ProspectResearch.Core.Fit;

namespace ProspectResearch.Tests.Fit;

/// <summary>
/// Tests for SiteJobs: craft trades, machine operators, construction labourers and site managers are on a
/// building site; office, sales and other jobs aren't; an ad without a code is shown.
/// </summary>
public class SiteJobsTests
{
    [Theory]
    [InlineData("7115", true)]   // carpenter
    [InlineData("7122", true)]   // floor layer
    [InlineData("8342", true)]   // earthmoving machine operator
    [InlineData("9313", true)]   // building construction labourer
    [InlineData("1323", true)]   // construction manager
    [InlineData("3123", true)]   // construction supervisor (foreman)
    [InlineData("2142", false)]  // civil engineer (office)
    [InlineData("3322", false)]  // sales representative
    [InlineData("4110", false)]  // office clerk
    [InlineData("2261", false)]  // dentist
    public void IsOnSite_ByTheOccupationCode(string code, bool expected)
    {
        Assert.Equal(expected, SiteJobs.IsOnSite(code));
    }

    [Fact]
    public void AnAdWithoutACode_IsShown()
    {
        Assert.True(SiteJobs.IsOnSite(null));
        Assert.True(SiteJobs.IsOnSite(" "));
    }
}
