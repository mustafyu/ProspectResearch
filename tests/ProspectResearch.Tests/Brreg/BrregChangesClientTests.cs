using ProspectResearch.Core.Brreg;

namespace ProspectResearch.Tests.Brreg;

/// <summary>
/// Tests for BrregChangesClient with a pretend Brønnøysund (FakeBrreg, no internet): the search for new
/// contractors asks for the right companies and reads them, the role change feed is read, and a company's
/// current daglig leder is found (only a person who still has the role; only the name).
/// </summary>
public class BrregChangesClientTests
{
    private const string Api = "/enhetsregisteret/api";

    private static BrregChangesClient ClientFor(FakeBrreg brreg) => new(new HttpClient(brreg));

    [Fact]
    public async Task SearchNewContractors_AsksForCompaniesInIndustries41To43_RegisteredInThePeriod()
    {
        var unit = FakeBrreg.Unit("914366240", "EKSEMPEL BYGG AS", "AS", "41.000", "1506", "MOLDE")
            .Replace("\"antallAnsatte\"", "\"registreringsdatoEnhetsregisteret\": \"2026-10-29\", \"antallAnsatte\"");
        var brreg = new FakeBrreg().Answer(
            $"{Api}/enheter?naeringskode=41,42,43&organisasjonsform=AS,ASA,ANS,DA"
            + "&fraRegistreringsdatoEnhetsregisteret=2026-10-14&tilRegistreringsdatoEnhetsregisteret=2026-11-04"
            + "&konkurs=false&underAvvikling=false&underTvangsavviklingEllerTvangsopplosning=false&size=1000&page=0",
            $$$"""{"_embedded": {"enheter": [{{{unit}}}]}, "page": {"number": 0, "totalPages": 1}}""");

        var found = await ClientFor(brreg).SearchNewContractorsAsync(new DateOnly(2026, 10, 14), new DateOnly(2026, 11, 4));

        var company = Assert.Single(found);
        Assert.Equal(("914366240", "EKSEMPEL BYGG AS", "AS", "41.000"), (company.OrgNumber, company.Name, company.OrganisationForm, company.IndustryCode));
        Assert.Equal(("1506", "15", new DateOnly(2026, 10, 29)), (company.MunicipalityNumber, company.CountyNumber, company.RegisteredOn));
    }

    [Fact]
    public async Task ReadRoleChanges_AsksFromTheTime_AndReadsOrgNumbersAndTimes()
    {
        var brreg = new FakeBrreg().Answer(
            $"{Api}/oppdateringer/roller?afterTime=2026-11-04T00:00:00.000Z&size=500",
            FakeBrreg.RoleChanges(("914366240", "2026-11-04T01:30:20.305Z"), ("964983003", "2026-11-04T02:45:10.196Z")));

        var changes = await ClientFor(brreg).ReadRoleChangesAsync(new DateTimeOffset(2026, 11, 4, 0, 0, 0, TimeSpan.Zero));

        Assert.Equal(["914366240", "964983003"], changes.Select(c => c.OrgNumber));
        Assert.Equal(new DateTimeOffset(2026, 11, 4, 2, 45, 10, 196, TimeSpan.Zero), changes[1].Time);
    }

    [Fact]
    public async Task GetCurrentLeader_GivesTheDagligLedersName_AndSinceWhen()
    {
        var brreg = new FakeBrreg().Answer($"{Api}/enheter/914366240/roller", FakeBrreg.Roles("KARI", "NORDMANN", "2026-10-30"));

        var leader = await ClientFor(brreg).GetCurrentLeaderAsync("914366240");

        Assert.Equal(new CurrentLeader("KARI NORDMANN", new DateOnly(2026, 10, 30)), leader);
    }

    [Fact]
    public async Task GetCurrentLeader_IsNull_WhenTheCompanyHasNone_OrIsUnknown()
    {
        var withoutLeader = """{"rollegrupper": [{"type": {"kode": "STYR"}, "sistEndret": "2020-01-01", "roller": []}]}""";
        var brreg = new FakeBrreg().Answer($"{Api}/enheter/914366240/roller", withoutLeader);

        Assert.Null(await ClientFor(brreg).GetCurrentLeaderAsync("914366240"));
        Assert.Null(await ClientFor(brreg).GetCurrentLeaderAsync("959870373")); // FakeBrreg: 404
    }
}
