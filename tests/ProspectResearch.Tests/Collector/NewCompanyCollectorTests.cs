using ProspectResearch.Core.Brreg;
using ProspectResearch.Core.Collector;
using ProspectResearch.Core.Events;
using ProspectResearch.Core.Models;
using ProspectResearch.Tests.Brreg;
using static ProspectResearch.Tests.Collector.CollectorTestHelpers;

namespace ProspectResearch.Tests.Collector;

/// <summary>
/// Tests for NewCompanyCollector: the first run looks 3 weeks back, later runs a week before the newest saved
/// new company, and each company becomes a "Ny bedrift" event. Brønnøysund is pretend, the database a test one.
/// </summary>
public class NewCompanyCollectorTests : IAsyncLifetime
{
    private const string Api = "/enhetsregisteret/api";

    private TestDatabase _db = null!;
    private EventStore _events = null!;

    public async ValueTask InitializeAsync()
    {
        _db = await TestDatabase.CreateAsync();
        _events = new EventStore(_db.DatabasePath, Clock);
    }

    public async ValueTask DisposeAsync()
    {
        await _db.DisposeAsync();
    }

    // The search address for companies registered between two days (as BrregChangesClient builds it).
    private static string SearchFor(string from, string to) =>
        $"{Api}/enheter?naeringskode=41,42,43&organisasjonsform=AS,ASA,ANS,DA"
        + $"&fraRegistreringsdatoEnhetsregisteret={from}&tilRegistreringsdatoEnhetsregisteret={to}"
        + "&konkurs=false&underAvvikling=false&underTvangsavviklingEllerTvangsopplosning=false&size=1000&page=0";

    private static string OneCompany(string registeredOn)
    {
        var unit = FakeBrreg.Unit("914366240", "EKSEMPEL BYGG AS", "AS", "41.000", "1506", "MOLDE")
            .Replace("\"naeringskode1\": {\"kode\": \"41.000\", \"beskrivelse\": \"...\"}",
                     "\"naeringskode1\": {\"kode\": \"41.000\", \"beskrivelse\": \"Oppføring av bygninger\"}")
            .Replace("\"antallAnsatte\"", $"\"registreringsdatoEnhetsregisteret\": \"{registeredOn}\", \"antallAnsatte\"");
        return $$$"""{"_embedded": {"enheter": [{{{unit}}}]}, "page": {"number": 0, "totalPages": 1}}""";
    }

    private NewCompanyCollector CollectorFor(FakeBrreg brreg) =>
        new(new BrregChangesClient(new HttpClient(brreg)), _events, Clock);

    [Fact]
    public async Task FirstRun_LooksThreeWeeksBack_AndSavesANyBedriftEvent()
    {
        // Today is 4 November, so 3 weeks back is 14 October.
        var brreg = new FakeBrreg().Answer(SearchFor("2026-10-14", "2026-11-04"), OneCompany("2026-10-29"));

        var summary = await CollectorFor(brreg).CollectAsync(cancellationToken: TestContext.Current.CancellationToken);

        Assert.Equal((1, 1), (summary.NoticesRead, summary.EventsAdded));
        var company = Assert.Single(await _events.ListPublishedSinceAsync(new DateOnly(2026, 10, 1)));
        Assert.Equal((EventType.NewCompany, DataSources.Brreg, "914366240"), (company.Type, company.Source, company.SourceId));
        Assert.Equal("Nyregistrert: Oppføring av bygninger", company.Title);
        Assert.Equal((new DateOnly(2026, 10, 29), "15"), (company.PublishedOn, company.CountyNumber));
        Assert.Equal(("914366240", "EKSEMPEL BYGG AS"), (company.ContractorOrgNumber, company.ContractorName));
        Assert.Equal("https://virksomhet.brreg.no/nb/oppslag/enheter/914366240", company.SourceUrl);
    }

    [Fact]
    public async Task LaterRun_StartsAWeekBeforeTheNewestSavedCompany()
    {
        await CollectorFor(new FakeBrreg().Answer(SearchFor("2026-10-14", "2026-11-04"), OneCompany("2026-11-02")))
            .CollectAsync(cancellationToken: TestContext.Current.CancellationToken);

        // The newest saved company was registered 2 November, so the next run starts 26 October.
        var brreg = new FakeBrreg().Answer(SearchFor("2026-10-26", "2026-11-04"), OneCompany("2026-11-02"));
        var second = await CollectorFor(brreg).CollectAsync(cancellationToken: TestContext.Current.CancellationToken);

        Assert.Equal((0, 1), (second.EventsAdded, second.EventsUpdated));
        Assert.Equal(new DateOnly(2026, 10, 26), second.From);
    }
}
