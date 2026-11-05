using ProspectResearch.Core.Geo;
using ProspectResearch.Tests.Brreg;

namespace ProspectResearch.Tests.Geo;

/// <summary>
/// Tests for KartverketClient and MunicipalityPointUpdater with a pretend Kartverket (FakeBrreg answers any
/// web address set up by the test, so it stands in for Kartverket too; no internet). The JSON uses
/// Kartverket's own field names.
/// </summary>
public class KartverketClientTests : IAsyncLifetime
{
    private const string Municipalities = "/kommuneinfo/v1/kommuner";

    private TestDatabase _db = null!;

    public async ValueTask InitializeAsync()
    {
        _db = await TestDatabase.CreateAsync();
    }

    public async ValueTask DisposeAsync()
    {
        await _db.DisposeAsync();
    }

    [Fact]
    public async Task GetMunicipalityPoint_ReadsLatitudeAndLongitude_TheRightWayRound()
    {
        var kartverket = new FakeBrreg().Answer($"{Municipalities}/1506",
            """{"kommunenummer": "1506", "kommunenavnNorsk": "Molde", "punktIOmrade": {"type": "Point", "coordinates": [8.1386, 62.6016]}}""");

        var point = await new KartverketClient(new HttpClient(kartverket)).GetMunicipalityPointAsync("1506", TestContext.Current.CancellationToken);

        Assert.Equal(new GeoPoint(62.6016, 8.1386), point);
    }

    [Fact]
    public async Task GetMunicipalityPoint_AnUnknownNumber_IsNull()
    {
        Assert.Null(await new KartverketClient(new HttpClient(new FakeBrreg())).GetMunicipalityPointAsync("9999", TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task FindAddress_TriesExactFirst_ThenForgiving()
    {
        var kartverket = new FakeBrreg()
            .Answer("/adresser/v1/sok?sok=Storgata%201%2C%206413%20Molde&fuzzy=false&treffPerSide=1", """{"adresser": []}""")
            .Answer("/adresser/v1/sok?sok=Storgata%201%2C%206413%20Molde&fuzzy=true&treffPerSide=1",
                """{"adresser": [{"adressetekst": "Storgata 1", "postnummer": "6413", "poststed": "MOLDE", "kommunenummer": "1506", "kommunenavn": "MOLDE", "representasjonspunkt": {"epsg": "EPSG:4258", "lat": 62.7347, "lon": 7.1543}}]}""");

        var found = await new KartverketClient(new HttpClient(kartverket)).FindAddressAsync("Storgata 1, 6413 Molde", TestContext.Current.CancellationToken);

        Assert.Equal(new FoundAddress("Storgata 1, 6413 MOLDE", "1506", "MOLDE", new GeoPoint(62.7347, 7.1543)), found);
        Assert.Equal(2, kartverket.Requests.Count);
    }

    [Fact]
    public async Task Updater_FetchesOnlyTheMissingPoints()
    {
        var store = new MunicipalityPointStore(_db.DatabasePath);
        await store.SaveAsync([new MunicipalityPoint { Number = "1506", Name = "Molde", Latitude = 62.6, Longitude = 8.1 }]);
        var kartverket = new FakeBrreg()
            .Answer(Municipalities, """[{"kommunenummer": "1506", "kommunenavnNorsk": "Molde"}, {"kommunenummer": "1508", "kommunenavnNorsk": "Ålesund"}]""")
            .Answer($"{Municipalities}/1508",
                """{"kommunenummer": "1508", "kommunenavnNorsk": "Ålesund", "punktIOmrade": {"type": "Point", "coordinates": [6.15, 62.47]}}""");

        var added = await new MunicipalityPointUpdater(new KartverketClient(new HttpClient(kartverket)), store, TimeSpan.Zero)
            .UpdateAsync(cancellationToken: TestContext.Current.CancellationToken);

        Assert.Equal(1, added);
        Assert.DoesNotContain($"{Municipalities}/1506", kartverket.Requests); // already saved
        var saved = await store.GetAllAsync();
        Assert.Equal(("Ålesund", 62.47, 6.15), (saved["1508"].Name, saved["1508"].Latitude, saved["1508"].Longitude));
    }
}
