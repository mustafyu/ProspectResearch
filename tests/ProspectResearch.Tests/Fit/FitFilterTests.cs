using ProspectResearch.Core.Events;
using ProspectResearch.Core.Fit;
using ProspectResearch.Core.Models;
using ProspectResearch.Core.Organisations;
using ProspectResearch.Core.Overview;

namespace ProspectResearch.Tests.Fit;

/// <summary>
/// Tests for FitFilter: the place is checked first (outside the area, or unknown), then bankrupt, big and
/// the kind of work. Tenders without a contractor only need the place; a contractor not looked up yet passes.
/// </summary>
public class FitFilterTests
{
    // A scaffolding and lift rental firm in Møre og Romsdal.
    private static readonly CustomerProfile Profile = new()
    {
        Rents = new HashSet<RentalCategory> { RentalCategory.Scaffolding, RentalCategory.Lifts },
        Counties = new HashSet<string> { "15" },
    };

    private static Organisation Builder(string industryCode = "41.000", int employees = 25) => new()
    {
        OrgNumber = "914366240", Found = true, Name = "EKSEMPEL BYGG AS", IndustryCode = industryCode, EmployeeCount = employees,
    };

    // A contract won in a county by a contractor (null = no named winner).
    private static EventRow Award(string? county, Organisation? winner, string? winnerOrgNumber = "914366240")
    {
        var e = new TriggerEvent
        {
            Source = DataSources.Doffin, SourceId = "2026-1", Type = EventType.ContractWon, PublishedOn = new DateOnly(2026, 11, 1),
            CountyNumber = county, ContractorOrgNumber = winnerOrgNumber,
        };
        return new EventRow(e, county, false, winner, null);
    }

    [Fact]
    public void ABuilderInTheArea_Fits()
    {
        Assert.True(FitFilter.Check(Award("15", Builder()), Profile).Fits);
    }

    [Fact]
    public void WorkInAnotherCounty_IsOutsideTheArea()
    {
        Assert.Equal(FitReason.OutsideArea, FitFilter.Check(Award("46", Builder()), Profile).Reason);
    }

    [Fact]
    public void WorkWithoutAKnownPlace_IsCountedAsPlaceUnknown()
    {
        Assert.Equal(FitReason.PlaceUnknown, FitFilter.Check(Award(null, Builder()), Profile).Reason);
    }

    [Fact]
    public void ABankruptContractor_DoesNotFit()
    {
        var bankrupt = Builder();
        bankrupt.IsBankrupt = true;

        Assert.Equal(FitReason.Bankrupt, FitFilter.Check(Award("15", bankrupt), Profile).Reason);
    }

    [Fact]
    public void ABigContractor_IsHidden_UnlessTheCustomerWantsThem()
    {
        var big = Builder(employees: 900);

        var hidden = FitFilter.Check(Award("15", big), Profile);
        var shown = FitFilter.Check(Award("15", big), Profile with { IncludeBigContractors = true });

        Assert.Equal((FitReason.BigContractor, "over 200 ansatte (Brønnøysund)"), (hidden.Reason, hidden.Detail));
        Assert.True(shown.Fits);
    }

    [Fact]
    public void AContractorWhoseWorkDoesntUseWhatTheCustomerRents_DoesNotFit()
    {
        // Groundworks (43.120) need site huts and lighting towers, not scaffolding or lifts.
        Assert.Equal(FitReason.WorkNotRented, FitFilter.Check(Award("15", Builder("43.120")), Profile).Reason);
    }

    [Fact]
    public void ATenderWithoutAContractor_OnlyNeedsThePlace()
    {
        Assert.True(FitFilter.Check(Award("15", null, winnerOrgNumber: null), Profile).Fits);
    }

    [Fact]
    public void AContractorNotLookedUpYet_Passes()
    {
        Assert.True(FitFilter.Check(Award("15", null), Profile).Fits);
    }
}
