using ProspectResearch.Core.Events;
using ProspectResearch.Core.Geo;
using ProspectResearch.Core.Models;
using ProspectResearch.Core.Organisations;
using ProspectResearch.Core.Overview;

namespace ProspectResearch.Tests.Overview;

/// <summary>
/// Tests for EventOverview: the county comes from the source, or else from a LOCAL buyer's address (never a
/// national buyer's); the work's municipality is a local buyer's (tenders, contracts) or the company's (job ads,
/// new companies, new leaders), only when it's in the work's county; only contract-won events can get "Ny i området".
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

    // ---- The work's municipality (for distances) ----

    private static readonly Dictionary<string, MunicipalityPoint> Points = new[]
    {
        new MunicipalityPoint { Number = "1563", Name = "Sunndal", Latitude = 62.67, Longitude = 8.56 },
        new MunicipalityPoint { Number = "3303", Name = "Kongsberg", Latitude = 59.668, Longitude = 9.650 },
    }.ToDictionary(p => p.Number);

    private static Dictionary<string, Organisation> WithMunicipalities()
    {
        var sunndal = new Organisation { OrgNumber = "964983003", Found = true, OrganisationForm = "KOMM", CountyNumber = "15", MunicipalityNumber = "1563" };
        var builder = new Organisation { OrgNumber = "914366240", Found = true, IndustryCode = "41.200", CountyNumber = "33", MunicipalityNumber = "3303" };
        return new[] { sunndal, builder }.ToDictionary(o => o.OrgNumber);
    }

    [Fact]
    public void WorkPlace_OfATender_IsTheLocalBuyersMunicipality()
    {
        var row = EventOverview.RowFor(Event(EventType.OpenTender, "15", "964983003"), WithMunicipalities(), Points);

        Assert.Equal(("1563", "Sunndal", WorkPlaceBasis.Buyer), (row.WorkMunicipalityNumber, row.WorkPlaceName, row.WorkPlaceBasis));
        Assert.Equal(Points["1563"].Point, row.WorkPoint);
    }

    [Fact]
    public void WorkPlace_FromABuyerInAnotherCounty_IsNotUsed()
    {
        // The source says Vestland; the buyer is in Møre og Romsdal: its municipality says nothing about the work.
        var row = EventOverview.RowFor(Event(EventType.OpenTender, "46", "964983003"), WithMunicipalities(), Points);

        Assert.Equal((null, WorkPlaceBasis.None), (row.WorkPoint, row.WorkPlaceBasis));
    }

    [Fact]
    public void WorkPlace_OfAJobAd_IsTheCompanysMunicipality()
    {
        var row = EventOverview.RowFor(Event(EventType.JobAd, "33", "964983003", contractor: "914366240"), WithMunicipalities(), Points);

        Assert.Equal(("Kongsberg", WorkPlaceBasis.Company), (row.WorkPlaceName, row.WorkPlaceBasis));
    }

    [Fact]
    public void WorkPlace_WithoutAPointForTheMunicipality_IsUnknown()
    {
        var row = EventOverview.RowFor(Event(EventType.OpenTender, "15", "964983003"), WithMunicipalities()); // no points

        Assert.Equal((null, null, WorkPlaceBasis.None), (row.WorkPoint, row.WorkMunicipalityNumber, row.WorkPlaceBasis));
    }

    [Fact]
    public void WorkPlace_InTheCountyOslo_IsOsloMunicipality()
    {
        // A national buyer (not a local public body) in Oslo: the county alone says where the work is.
        var points = new Dictionary<string, MunicipalityPoint>(Points)
        {
            ["0301"] = new MunicipalityPoint { Number = "0301", Name = "Oslo", Latitude = 59.91, Longitude = 10.75 },
        };

        var row = EventOverview.RowFor(Event(EventType.OpenTender, "03", "971278374"), Known, points);

        Assert.Equal(("0301", "Oslo", WorkPlaceBasis.County), (row.WorkMunicipalityNumber, row.WorkPlaceName, row.WorkPlaceBasis));
    }

    // ---- E7e: national buyers ----

    [Fact]
    public void ANationalBuyersNotice_NamingOnlyItsHeadOfficeCounty_HasNoKnownPlace()
    {
        // Statsbygg (head office in Oslo) with "Oslo" as the only place: the work could be anywhere.
        var points = new Dictionary<string, MunicipalityPoint>(Points)
        {
            ["0301"] = new MunicipalityPoint { Number = "0301", Name = "Oslo", Latitude = 59.91, Longitude = 10.75 },
        };
        var tender = Event(EventType.OpenTender, "03", "971278374");
        tender.BuyerName = "Statsbygg";

        var row = EventOverview.RowFor(tender, Known, points);

        Assert.Equal(WorkPlaceBasis.BuyersHeadOffice, row.WorkPlaceBasis);
        Assert.Null(row.WorkMunicipalityNumber);
        Assert.Equal("03", row.CountyNumber); // kept for the delivery area
    }

    [Fact]
    public void ANationalBuyersNotice_NamingAnotherCounty_KeepsThatCounty()
    {
        var tender = Event(EventType.OpenTender, "46", "971278374");
        tender.BuyerName = "STATSBYGG";

        var row = EventOverview.RowFor(tender, Known, Points);

        Assert.Equal("46", row.CountyNumber);
        Assert.NotEqual(WorkPlaceBasis.BuyersHeadOffice, row.WorkPlaceBasis);
    }
}
