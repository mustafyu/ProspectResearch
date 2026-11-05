using ProspectResearch.Core.Events;
using ProspectResearch.Core.Models;
using ProspectResearch.Core.Organisations;
using ProspectResearch.Core.Overview;

namespace ProspectResearch.Tests.Overview;

/// <summary>
/// Tests for EventOverview: the county comes from the source, or else from a LOCAL buyer's address (never a
/// national buyer's), and only contract-won events can get "Ny i området".
/// </summary>
public class EventOverviewTests
{
    private static readonly Organisation Municipality = new()
    {
        OrgNumber = "964983003", Found = true, OrganisationForm = "KOMM", CountyNumber = "15", MunicipalityName = "SUNNDAL",
    };

    // A national state body registered in Oslo that builds all over Norway.
    private static readonly Organisation StateBody = new()
    {
        OrgNumber = "971278374", Found = true, OrganisationForm = "SF", CountyNumber = "03", MunicipalityName = "OSLO",
    };

    private static readonly Organisation ContractorFromKongsberg = new()
    {
        OrgNumber = "914366240", Found = true, IndustryCode = "41.200", CountyNumber = "33", MunicipalityName = "KONGSBERG",
    };

    private static readonly Dictionary<string, Organisation> Known = new[] { Municipality, StateBody, ContractorFromKongsberg }
        .ToDictionary(o => o.OrgNumber);

    private static TriggerEvent Event(EventType type, string? county, string buyer, string? contractor = null) => new()
    {
        Source = DataSources.Doffin, SourceId = "2026-1", Type = type, PublishedOn = new DateOnly(2026, 11, 1),
        CountyNumber = county, BuyerOrgNumber = buyer, ContractorOrgNumber = contractor,
    };

    [Fact]
    public void County_FromTheSource_WinsOverTheBuyer()
    {
        var row = EventOverview.RowFor(Event(EventType.OpenTender, "46", Municipality.OrgNumber), Known);

        Assert.Equal(("46", false), (row.CountyNumber, row.CountyFromBuyer));
    }

    [Fact]
    public void County_Missing_ComesFromALocalBuyersAddress()
    {
        var row = EventOverview.RowFor(Event(EventType.OpenTender, null, Municipality.OrgNumber), Known);

        Assert.Equal(("15", true), (row.CountyNumber, row.CountyFromBuyer));
    }

    [Fact]
    public void County_Missing_StaysUnknown_ForANationalBuyer()
    {
        var row = EventOverview.RowFor(Event(EventType.OpenTender, null, StateBody.OrgNumber), Known);

        Assert.Null(row.CountyNumber); // Statsbygg's Oslo address says nothing about where it builds
    }

    [Fact]
    public void ContractWon_ByAContractorFromElsewhere_IsNewInTheArea()
    {
        var row = EventOverview.RowFor(Event(EventType.ContractWon, null, Municipality.OrgNumber, ContractorFromKongsberg.OrgNumber), Known);

        Assert.Same(ContractorFromKongsberg, row.Contractor);
        Assert.Equal("Hovedkontor i Kongsberg (Buskerud), ingen avdeling i Møre og Romsdal (Brønnøysund)", row.NewInAreaReason);
    }

    [Fact]
    public void ATender_NeverGetsTheTag()
    {
        var row = EventOverview.RowFor(Event(EventType.OpenTender, "15", Municipality.OrgNumber, ContractorFromKongsberg.OrgNumber), Known);

        Assert.Null(row.NewInAreaReason);
    }
}
