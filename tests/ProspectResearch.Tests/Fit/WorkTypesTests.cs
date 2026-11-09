using ProspectResearch.Core.Fit;

namespace ProspectResearch.Tests.Fit;

/// <summary>
/// Tests for WorkTypes (the first guesses of which contractors use what): codes match by their start, and a
/// contractor matches when it uses at least one of the things the customer rents.
/// </summary>
public class WorkTypesTests
{
    [Theory]
    [InlineData("41.000", RentalCategory.Scaffolding, true)]    // builders
    [InlineData("43.340", RentalCategory.Scaffolding, true)]    // painters (43.3)
    [InlineData("43.120", RentalCategory.Scaffolding, false)]   // groundworks
    [InlineData("43.120", RentalCategory.LightingTowers, true)]
    [InlineData("42.110", RentalCategory.LightingTowers, true)] // roads
    [InlineData("43.221", RentalCategory.Dehumidifiers, true)]  // plumbers (water damage)
    [InlineData("43.210", RentalCategory.Toilets, true)]        // every contractor needs toilets
    [InlineData("78.200", RentalCategory.Toilets, false)]       // construction staffing isn't a contractor
    public void UsesAny_MatchesTheIndustryCodesStart(string code, RentalCategory category, bool expected)
    {
        Assert.Equal(expected, WorkTypes.UsesAny(code, [category]));
    }

    [Fact]
    public void UsesAny_OneOfSeveralCategoriesIsEnough_AndAnUnknownCodeNever()
    {
        Assert.True(WorkTypes.UsesAny("43.120", [RentalCategory.Scaffolding, RentalCategory.SiteHuts]));
        Assert.False(WorkTypes.UsesAny(null, [RentalCategory.Toilets]));
    }

    [Fact]
    public void EveryCategory_HasWorkTypes()
    {
        Assert.All(Enum.GetValues<RentalCategory>(), category => Assert.NotEmpty(WorkTypes.PrefixesFor(category)));
    }

    // ---- E7e: the openers' stricter list ----

    [Theory]
    [InlineData("41.000", true)]   // building construction
    [InlineData("43.410", true)]   // roofing
    [InlineData("43.340", true)]   // painting and glazing
    [InlineData("43.910", true)]   // masonry
    [InlineData("43.330", false)]  // floors and walls (tiles)
    [InlineData("43.220", false)]  // plumbing, heating (heat pumps)
    [InlineData("43.210", false)]  // electrical installation
    public void ForAnOpener_ScaffoldingAndLifts_UseOnlyBuildingTrades(string code, bool expected)
    {
        Assert.Equal(expected, WorkTypes.UsesAny(code, [RentalCategory.Scaffolding, RentalCategory.Lifts], forOpener: true));
    }

    [Fact]
    public void ForAContract_TheWiderListStillCounts()
    {
        Assert.True(WorkTypes.UsesAny("43.330", [RentalCategory.Scaffolding]));                    // a contract won by a tiler
        Assert.True(WorkTypes.UsesAny("43.330", [RentalCategory.Toilets], forOpener: true));       // other categories: as before
    }
}
