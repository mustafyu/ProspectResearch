using ProspectResearch.Core.Events;
using ProspectResearch.Core.Fit;
using ProspectResearch.Core.Geo;
using ProspectResearch.Core.Models;
using ProspectResearch.Core.Organisations;
using ProspectResearch.Core.Overview;
using ProspectResearch.Core.Relevance;

namespace ProspectResearch.Tests.Fit;

/// <summary>
/// Tests for FitFilter: the place is checked first (outside the area, or unknown), then bankrupt, big and
/// the kind of work. Tenders without a contractor only need the place; a contractor not looked up yet passes.
/// </summary>
public class FitFilterTests
{
    // A scaffolding and lift rental firm with a depot in Molde (Møre og Romsdal), delivering 50 km.
    private static readonly GeoPoint Molde = new(62.737, 7.159);
    private static readonly CustomerProfile Profile = new()
    {
        Rents = new HashSet<RentalCategory> { RentalCategory.Scaffolding, RentalCategory.Lifts },
        Depots = [new Depot("Storgata 1, 6413 MOLDE", "1506", Molde)],
        RadiusKm = 50,
    };

    private static Organisation Builder(string industryCode = "41.000", int employees = 25) => new()
    {
        OrgNumber = "914366240", Found = true, Name = "EKSEMPEL BYGG AS", IndustryCode = industryCode, EmployeeCount = employees,
    };

    // A contract won in a county by a contractor (null = no named winner), optionally at a known point.
    private static EventRow Award(string? county, Organisation? winner, string? winnerOrgNumber = "914366240", GeoPoint? at = null)
    {
        var e = new TriggerEvent
        {
            Source = DataSources.Doffin, SourceId = "2026-1", Type = EventType.ContractWon, PublishedOn = new DateOnly(2026, 11, 1),
            CountyNumber = county, ContractorOrgNumber = winnerOrgNumber,
        };
        return new EventRow(e, county, false, winner, null, WorkPoint: at, WorkPlaceName: at == null ? null : "Et sted",
            WorkPlaceBasis: at == null ? WorkPlaceBasis.None : WorkPlaceBasis.Buyer);
    }

    [Fact]
    public void WorkWithinTheRadius_Fits_WithItsDistance()
    {
        var fit = FitFilter.Check(Award("15", Builder(), at: new GeoPoint(62.80, 7.30)), Profile); // about 10 km away

        Assert.True(fit.Fits);
        Assert.InRange(fit.DistanceKm!.Value, 8, 12);
        Assert.Equal("1506", fit.NearestDepot!.MunicipalityNumber);
    }

    [Fact]
    public void WorkBeyondTheRadius_IsOutside_EvenInTheSameCounty()
    {
        var alesund = new GeoPoint(62.472, 6.155); // about 60 km from Molde

        Assert.Equal(FitReason.OutsideArea, FitFilter.Check(Award("15", Builder(), at: alesund), Profile).Reason);
        Assert.True(FitFilter.Check(Award("15", Builder(), at: alesund), Profile with { RadiusKm = null }).Fits); // whole county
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

    // ---- Kind of work (E7b) ----

    // An open tender in Molde with these CPV codes and this title (no contractor).
    private static EventRow Tender(string cpv, string title)
    {
        var e = new TriggerEvent
        {
            Source = DataSources.Doffin, SourceId = "2026-2", Type = EventType.OpenTender, PublishedOn = new DateOnly(2026, 11, 1),
            CountyNumber = "15", Title = title, CpvCodes = cpv,
        };
        return new EventRow(e, "15", false, null, null, WorkPoint: Molde, WorkPlaceName: "Molde", WorkPlaceBasis: WorkPlaceBasis.Buyer);
    }

    [Fact]
    public void ATenderWhoseWorkDoesntUseWhatTheyRent_IsHidden_ForThatReason()
    {
        var broadband = Tender("45231600,45000000", "Utbygging av bredbånd i Molde");

        Assert.Equal(FitReason.WorkKindNotRented, FitFilter.Check(broadband, Profile).Reason);
        // Site huts are used on a broadband rollout.
        Assert.True(FitFilter.Check(broadband, Profile with { Rents = new HashSet<RentalCategory> { RentalCategory.SiteHuts } }).Fits);
    }

    [Fact]
    public void ATenderTheRulesCantTell_IsShown()
    {
        Assert.True(FitFilter.Check(Tender("45000000,71000000", "Nye Molde helsetun"), Profile).Fits);
    }

    [Fact]
    public void AContractWithAKnownKindOfWork_Fits_WhateverTheWinnersIndustry()
    {
        var award = Award("15", Builder("43.120"), at: Molde); // a groundworks company…
        award.Event.CpvCodes = "45210000";                     // …winning a building contract
        award.Event.Title = "Ny barnehage";

        Assert.True(FitFilter.Check(award, Profile).Fits);
    }

    // ---- E7e: job ads and openers ----

    // A job ad or a new company in Molde from a contractor with this industry code.
    private static EventRow Opener(EventType type, string industryCode, string? occupation = null)
    {
        var e = new TriggerEvent
        {
            Source = DataSources.Nav, SourceId = "ad-1", Type = type, PublishedOn = new DateOnly(2026, 11, 1),
            CountyNumber = "15", ContractorOrgNumber = "914366240", OccupationCode = occupation,
        };
        return new EventRow(e, "15", false, Builder(industryCode), null, WorkPoint: Molde, WorkPlaceName: "Molde",
            WorkPlaceBasis: WorkPlaceBasis.Company);
    }

    [Fact]
    public void AnOfficeJob_IsHidden_ASiteJobFits()
    {
        var withOpeners = Profile with { IncludeOpeners = true };
        Assert.Equal(FitReason.JobNotOnSite, FitFilter.Check(Opener(EventType.JobAd, "41.000", "2142"), withOpeners).Reason);
        Assert.True(FitFilter.Check(Opener(EventType.JobAd, "41.000", "7115"), withOpeners).Fits);
    }

    [Fact]
    public void ANewTilingCompany_DoesntFitScaffolding_ButATilersContractDoes()
    {
        Assert.Equal(FitReason.WorkNotRented, FitFilter.Check(Opener(EventType.NewCompany, "43.330"), Profile with { IncludeOpeners = true }).Reason);
        Assert.True(FitFilter.Check(Award("15", Builder("43.330"), at: Molde), Profile).Fits);
    }

    [Fact]
    public void JobAdsNewCompaniesAndNewLeaders_AreHiddenUnlessSwitchedOn()
    {
        foreach (var type in new[] { EventType.JobAd, EventType.NewCompany, EventType.NewLeader })
        {
            Assert.Equal(FitReason.OpenersOff, FitFilter.Check(Opener(type, "41.000", "7115"), Profile).Reason);
            Assert.True(FitFilter.Check(Opener(type, "41.000", "7115"), Profile with { IncludeOpeners = true }).Fits);
        }
    }

    [Fact]
    public void TheVerdictForWhatTheCustomerRents_DecidesTendersAndContracts_AndUnsureIsTagged()
    {
        var at = new GeoPoint(62.80, 7.30); // inside the area
        EventRow WithWork(TenderClass work) => Award("15", Builder(), at: at) with { Work = work };
        var road = new TenderClass(WorkKind.RoadOperation, WorkKindBasis.Title, "driftskontrakt", false) { IsHardRule = true };
        var huts = Profile with { Rents = new HashSet<RentalCategory> { RentalCategory.SiteHuts } };

        var forScaffolding = FitFilter.Check(WithWork(road), Profile);
        var forHuts = FitFilter.Check(WithWork(road), huts);

        Assert.Equal(FitReason.WorkKindNotRented, forScaffolding.Reason);
        Assert.True(forHuts.Fits);
        Assert.True(forHuts.IsUnsure); // tagged "usikker" on the page
        Assert.False(FitFilter.Check(WithWork(road with { Kind = WorkKind.Building, IsHardRule = false }), huts).IsUnsure);
    }
}
