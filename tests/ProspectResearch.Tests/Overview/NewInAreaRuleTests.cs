using ProspectResearch.Core.Organisations;
using ProspectResearch.Core.Overview;

namespace ProspectResearch.Tests.Overview;

/// <summary>
/// Tests for the "Ny i området" rule (PRODUCT_DIRECTION.md): only a contractor from another county, without
/// a branch in the work's county, gets the tag; and the reason names where it's from and the source.
/// </summary>
public class NewInAreaRuleTests
{
    // A contractor registered in Kongsberg (Buskerud), with a branch in Vestland.
    private static Organisation Contractor(string industryCode = "42.130", string subUnitCounties = "33,46") => new()
    {
        OrgNumber = "914366240",
        Found = true,
        IndustryCode = industryCode,
        MunicipalityName = "KONGSBERG",
        CountyNumber = "33",
        SubUnitCounties = subUnitCounties,
    };

    [Fact]
    public void ContractorFromAnotherCounty_WithoutABranchThere_GetsTheTag_WithTheReason()
    {
        Assert.Equal(
            "Hovedkontor i Kongsberg (Buskerud), ingen avdeling i Møre og Romsdal (Brønnøysund)",
            NewInAreaRule.Reason("15", Contractor()));
    }

    [Fact]
    public void ContractorFromTheSameCounty_DoesNotGetIt()
    {
        Assert.Null(NewInAreaRule.Reason("33", Contractor()));
    }

    [Fact]
    public void ContractorWithABranchInTheCounty_DoesNotGetIt()
    {
        Assert.Null(NewInAreaRule.Reason("46", Contractor())); // has a branch in Vestland
    }

    [Fact]
    public void NotAContractor_DoesNotGetIt()
    {
        Assert.Null(NewInAreaRule.Reason("15", Contractor(industryCode: "46.630"))); // an equipment supplier
    }

    [Fact]
    public void UnknownCountyOrWinner_DoesNotGetIt()
    {
        Assert.Null(NewInAreaRule.Reason(null, Contractor()));
        Assert.Null(NewInAreaRule.Reason("15", null));
        Assert.Null(NewInAreaRule.Reason("15", new Organisation { OrgNumber = "959870373", Found = false }));
    }

    [Fact]
    public void AWinningBranch_IsCalledAnAvdeling()
    {
        var branch = Contractor(subUnitCounties: "");
        branch.IsSubUnit = true;

        Assert.StartsWith("Avdeling i Kongsberg", NewInAreaRule.Reason("15", branch));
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
