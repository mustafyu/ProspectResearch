using ProspectResearch.Core.Fit;

namespace ProspectResearch.Tests.Fit;

/// <summary>Tests for CustomerProfile.Validate: something to rent, somewhere to deliver, real counties.</summary>
public class CustomerProfileTests
{
    [Fact]
    public void AComplete_Setup_IsFine()
    {
        var profile = new CustomerProfile
        {
            Rents = new HashSet<RentalCategory> { RentalCategory.Lifts },
            Counties = new HashSet<string> { "15", "46" },
        };

        Assert.Empty(profile.Validate());
        Assert.False(profile.IncludeBigContractors); // off by default
    }

    [Fact]
    public void AnEmptyOrWrongSetup_GivesCodesTheWebsiteCanTranslate()
    {
        var profile = new CustomerProfile
        {
            Rents = new HashSet<RentalCategory>(),
            Counties = new HashSet<string> { "30" }, // Viken, before 2024
        };

        Assert.Equal(["noRentals", "unknownCounty"], profile.Validate());
        Assert.Contains("noCounties", (profile with { Counties = new HashSet<string>() }).Validate());
    }
}
