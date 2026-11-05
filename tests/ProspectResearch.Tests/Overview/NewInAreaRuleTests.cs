using ProspectResearch.Core.Geo;
using ProspectResearch.Core.Organisations;
using ProspectResearch.Core.Overview;

namespace ProspectResearch.Tests.Overview;

/// <summary>
/// Tests for the "Ny i området" rule (PRODUCT_DIRECTION.md): only a contractor from far away (more than 100 km
/// in a straight line, no branch within 100 km) gets the tag when the work's municipality is known; otherwise
/// by county (from another county, no branch there). The reason names where it's from and the source.
/// </summary>
public class NewInAreaRuleTests
{
    // Real points (roughly) for the places used below.
    private static readonly Dictionary<string, MunicipalityPoint> Points = new[]
    {
        new MunicipalityPoint { Number = "3303", Name = "Kongsberg", Latitude = 59.668, Longitude = 9.650 },
        new MunicipalityPoint { Number = "1506", Name = "Molde", Latitude = 62.737, Longitude = 7.159 },
        new MunicipalityPoint { Number = "0301", Name = "Oslo", Latitude = 59.913, Longitude = 10.739 },
        new MunicipalityPoint { Number = "3205", Name = "Lillestrøm", Latitude = 59.956, Longitude = 11.050 },
    }.ToDictionary(p => p.Number);

    private static readonly Dictionary<string, MunicipalityPoint> NoPoints = new();

    // A contractor registered in Kongsberg (Buskerud), with a branch in Vestland.
    private static Organisation Contractor(string industryCode = "42.130", string subUnitCounties = "33,46") => new()
    {
        OrgNumber = "914366240",
        Found = true,
        IndustryCode = industryCode,
        MunicipalityName = "KONGSBERG",
        MunicipalityNumber = "3303",
        CountyNumber = "33",
        SubUnitCounties = subUnitCounties,
    };

    // ---- By distance (the work's municipality is known) ----

    [Fact]
    public void ByDistance_AWinnerFarAway_WithoutABranchNear_GetsTheTag()
    {
        Assert.Equal(
            "Hovedkontor i Kongsberg, ca. 370 km unna i luftlinje; ingen avdeling innen 100 km (Brønnøysund)",
            NewInAreaRule.Reason("15", Points["1506"].Point, Contractor(), Points));
    }

    [Fact]
    public void ByDistance_ANeighbour_IsNotNew_EvenFromAnotherCounty()
    {
        // Lillestrøm (Akershus) → Oslo is about 20 km: the county test used to tag this.
        var fromLillestrom = Contractor();
        fromLillestrom.MunicipalityNumber = "3205";
        fromLillestrom.CountyNumber = "32";

        Assert.Null(NewInAreaRule.Reason("03", Points["0301"].Point, fromLillestrom, Points));
    }

    [Fact]
    public void ByDistance_ABranchNearTheWork_MeansNotNew()
    {
        var withBranchInMolde = Contractor();
        withBranchInMolde.SubUnitMunicipalities = "3303,1506";

        Assert.Null(NewInAreaRule.Reason("15", Points["1506"].Point, withBranchInMolde, Points));
    }

    // ---- Only the county known: distance to the nearest municipality in it ----

    [Fact]
    public void CountyOnly_FarFromTheWholeCounty_GetsTheTag()
    {
        // Kongsberg → Molde (the only Møre og Romsdal point here) is about 370 km.
        Assert.Equal(
            "Hovedkontor i Kongsberg, over 100 km fra Møre og Romsdal i luftlinje; ingen avdeling i fylket (Brønnøysund)",
            NewInAreaRule.Reason("15", null, Contractor(), Points));
    }

    [Fact]
    public void CountyOnly_NextToTheCounty_IsNotNew()
    {
        // From Lillestrøm (Akershus), Oslo is about 20 km away: the work could be close.
        var fromLillestrom = Contractor();
        fromLillestrom.MunicipalityNumber = "3205";
        fromLillestrom.CountyNumber = "32";

        Assert.Null(NewInAreaRule.Reason("03", null, fromLillestrom, Points));
    }

    // ---- By county alone (no municipality points fetched yet) ----

    [Fact]
    public void ContractorFromAnotherCounty_WithoutABranchThere_GetsTheTag_WithTheReason()
    {
        Assert.Equal(
            "Hovedkontor i Kongsberg (Buskerud), ingen avdeling i Møre og Romsdal (Brønnøysund)",
            NewInAreaRule.Reason("15", null, Contractor(), NoPoints));
    }

    [Fact]
    public void ContractorFromTheSameCounty_DoesNotGetIt()
    {
        Assert.Null(NewInAreaRule.Reason("33", null, Contractor(), NoPoints));
    }

    [Fact]
    public void ContractorWithABranchInTheCounty_DoesNotGetIt()
    {
        Assert.Null(NewInAreaRule.Reason("46", null, Contractor(), NoPoints)); // has a branch in Vestland
    }

    [Fact]
    public void NotAContractor_DoesNotGetIt()
    {
        Assert.Null(NewInAreaRule.Reason("15", null, Contractor(industryCode: "46.630"), NoPoints)); // an equipment supplier
    }

    [Fact]
    public void UnknownCountyOrWinner_DoesNotGetIt()
    {
        Assert.Null(NewInAreaRule.Reason(null, null, Contractor(), NoPoints));
        Assert.Null(NewInAreaRule.Reason("15", null, null, NoPoints));
        Assert.Null(NewInAreaRule.Reason("15", null, new Organisation { OrgNumber = "959870373", Found = false }, NoPoints));
    }

    [Fact]
    public void AWinningBranch_IsCalledAnAvdeling()
    {
        var branch = Contractor(subUnitCounties: "");
        branch.IsSubUnit = true;

        Assert.StartsWith("Avdeling i Kongsberg", NewInAreaRule.Reason("15", null, branch, NoPoints));
    }

    [Theory]
    [InlineData("KONGSBERG", "Kongsberg")]
    [InlineData("NORDRE LAND", "Nordre Land")]
    [InlineData("AURSKOG-HØLAND", "Aurskog-Høland")]
    [InlineData("NORE OG UVDAL", "Nore og Uvdal")]
    [InlineData(null, "ukjent kommune")]
    public void Town_TurnsBrønnøysundsCapitalsIntoANormalName(string? name, string expected)
    {
        Assert.Equal(expected, NewInAreaRule.Town(name));
    }
}
