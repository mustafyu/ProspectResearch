using ProspectResearch.Core.Brreg;
using static ProspectResearch.Tests.Brreg.FakeBrreg; // lets the tests write Unit(...) instead of FakeBrreg.Unit(...)

namespace ProspectResearch.Tests.Brreg;

/// <summary>
/// Tests for BrregOrganisationClient with a pretend Brønnøysund (FakeBrreg, no internet): a contractor gets
/// its branches' counties (over several pages), a non-contractor isn't asked about branches, a sub-unit's
/// number is found through /underenheter, and an unknown number gives Found = false.
/// </summary>
public class BrregOrganisationClientTests
{
    private const string Api = "/enhetsregisteret/api";

    [Fact]
    public async Task Contractor_GetsItsDetails_AndTheCountiesOfItsBranches()
    {
        var brreg = new FakeBrreg()
            .Answer($"{Api}/enheter/914366240", Unit("914366240", "EKSEMPEL BYGG AS", "AS", "41.200", "3303", "KONGSBERG"))
            .Answer($"{Api}/underenheter?overordnetEnhet=914366240&size=1000&page=0", SubUnitPage(0, 2, "3303", "4601"))
            .Answer($"{Api}/underenheter?overordnetEnhet=914366240&size=1000&page=1", SubUnitPage(1, 2, "4601", "0301", "2111"));

        var organisation = await new BrregOrganisationClient(new HttpClient(brreg)).GetAsync("914366240");

        Assert.True(organisation.Found);
        Assert.False(organisation.IsSubUnit);
        Assert.Equal("EKSEMPEL BYGG AS", organisation.Name);
        Assert.Equal("AS", organisation.OrganisationForm);
        Assert.Equal("41.200", organisation.IndustryCode);
        Assert.Equal(("3303", "KONGSBERG", "33"), (organisation.MunicipalityNumber, organisation.MunicipalityName, organisation.CountyNumber));
        Assert.Equal(25, organisation.EmployeeCount);
        // Both pages read; each county once, sorted; Svalbard (2111) isn't a county.
        Assert.Equal("03,33,46", organisation.SubUnitCounties);
        Assert.Equal("0301,3303,4601", organisation.SubUnitMunicipalities);
        Assert.Null(organisation.RevenueNok); // FakeBrreg has no accounts for it (404)
    }

    [Fact]
    public async Task Contractor_GetsItsLatestRevenue_FromItsOwnAccounts()
    {
        // Regnskapsregisteret: the company's own accounts (SELSKAP) for 2024 and 2025, and group accounts.
        var accounts = """
            [{"regnskapstype": "SELSKAP", "regnskapsperiode": {"tilDato": "2025-12-31"},
              "resultatregnskapResultat": {"driftsresultat": {"driftsinntekter": {"sumDriftsinntekter": 640000000}}}},
             {"regnskapstype": "SELSKAP", "regnskapsperiode": {"tilDato": "2024-12-31"},
              "resultatregnskapResultat": {"driftsresultat": {"driftsinntekter": {"sumDriftsinntekter": 580000000}}}},
             {"regnskapstype": "KONSERN", "regnskapsperiode": {"tilDato": "2025-12-31"},
              "resultatregnskapResultat": {"driftsresultat": {"driftsinntekter": {"sumDriftsinntekter": 900000000}}}}]
            """;
        var brreg = new FakeBrreg()
            .Answer($"{Api}/enheter/914366240", Unit("914366240", "EKSEMPEL BYGG AS", "AS", "41.000", "3303", "KONGSBERG"))
            .Answer($"{Api}/underenheter?overordnetEnhet=914366240&size=1000&page=0", SubUnitPage(0, 1, "3303"))
            .Answer("/regnskapsregisteret/regnskap/914366240", accounts);

        var organisation = await new BrregOrganisationClient(new HttpClient(brreg)).GetAsync("914366240");

        Assert.Equal((640_000_000L, 2025), (organisation.RevenueNok!.Value, organisation.RevenueYear!.Value));
    }

    [Fact]
    public async Task NotAContractor_IsNotAskedAboutBranches()
    {
        var brreg = new FakeBrreg()
            .Answer($"{Api}/enheter/964983003", Unit("964983003", "EKSEMPEL KOMMUNE", "KOMM", "84.110", "1563", "SUNNDAL"));

        var organisation = await new BrregOrganisationClient(new HttpClient(brreg)).GetAsync("964983003");

        Assert.True(organisation.IsLocalPublicBody);
        Assert.Equal("15", organisation.CountyNumber);
        Assert.Equal("", organisation.SubUnitCounties);
        Assert.Single(brreg.Requests);
    }

    [Fact]
    public async Task ASubUnitsNumber_IsFoundThroughUnderenheter()
    {
        var subUnit = """
            {"organisasjonsnummer": "976101286", "navn": "EKSEMPEL BYGG AS AVD MOLDE", "overordnetEnhet": "914366240",
             "naeringskode1": {"kode": "41.200"}, "beliggenhetsadresse": {"kommune": "MOLDE", "kommunenummer": "1506"}}
            """;
        var brreg = new FakeBrreg().Answer($"{Api}/underenheter/976101286", subUnit);

        var organisation = await new BrregOrganisationClient(new HttpClient(brreg)).GetAsync("976101286");

        Assert.True(organisation.Found);
        Assert.True(organisation.IsSubUnit);
        Assert.Equal("914366240", organisation.ParentOrgNumber); // the company the branch belongs to
        Assert.Equal(("1506", "15"), (organisation.MunicipalityNumber, organisation.CountyNumber));
        Assert.Equal([$"{Api}/enheter/976101286", $"{Api}/underenheter/976101286"], brreg.Requests);
    }

    [Fact]
    public async Task AnUnknownNumber_IsNotFound()
    {
        var organisation = await new BrregOrganisationClient(new HttpClient(new FakeBrreg())).GetAsync("959870373");

        Assert.False(organisation.Found);
        Assert.Equal("959870373", organisation.OrgNumber);
        Assert.Null(organisation.Name);
    }
}
