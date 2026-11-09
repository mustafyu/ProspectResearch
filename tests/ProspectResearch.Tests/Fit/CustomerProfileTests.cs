using ProspectResearch.Core.Fit;
using ProspectResearch.Core.Geo;

namespace ProspectResearch.Tests.Fit;

/// <summary>Tests for CustomerProfile.Validate: something to rent, a depot in Norway, a sensible radius.</summary>
public class CustomerProfileTests
{
    private static readonly Depot Molde = new("Storgata 1, 6413 MOLDE", "1506", new GeoPoint(62.737, 7.159));

    [Fact]
    public void AComplete_Setup_IsFine()
    {
        var profile = new CustomerProfile
        {
            Rents = new HashSet<RentalCategory> { RentalCategory.Lifts },
            Depots = [Molde],
            RadiusKm = 30,
        };

        Assert.Empty(profile.Validate());
        Assert.False(profile.IncludeBigContractors); // off by default
        Assert.False(profile.IncludeOpeners);        // job ads, new companies, new leaders: off by default
        Assert.Equal(["15"], profile.DepotCounties);
        Assert.Empty((profile with { RadiusKm = null }).Validate()); // null = the whole county
    }

    [Fact]
    public void AnEmptyOrWrongSetup_GivesCodesTheWebsiteCanTranslate()
    {
        var profile = new CustomerProfile
        {
            Rents = new HashSet<RentalCategory>(),
            Depots = [Molde with { MunicipalityNumber = "2111" }], // Svalbard: not in a county
            RadiusKm = 0,
        };

        Assert.Equal(["noRentals", "depotOutsideCounties", "badRadius"], profile.Validate());
        Assert.Contains("noDepots", (profile with { Depots = [] }).Validate());
    }
}
