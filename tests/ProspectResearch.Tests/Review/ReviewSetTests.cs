using ProspectResearch.Core.Events;
using ProspectResearch.Core.Fit;
using ProspectResearch.Core.Geo;
using ProspectResearch.Core.Models;
using ProspectResearch.Core.Organisations;
using ProspectResearch.Core.Overview;
using ProspectResearch.Core.Review;

namespace ProspectResearch.Tests.Review;

/// <summary>
/// Tests for ReviewSet on a test database: recent tenders and contracts near a place are in the review with
/// today's outcome per rental type, rows just outside the radius are too, far rows aren't, an award with two
/// winners is one row, and the national sample comes from other counties.
/// </summary>
public class ReviewSetTests : IAsyncLifetime
{
    private static readonly DateOnly Today = new(2026, 11, 9);
    private static readonly GeoPoint MoldeCentre = new(62.737, 7.159);

    private TestDatabase _db = null!;
    private EventStore _events = null!;
    private MunicipalityPointStore _points = null!;

    public async ValueTask InitializeAsync()
    {
        _db = await TestDatabase.CreateAsync();
        _events = new EventStore(_db.DatabasePath);
        _points = new MunicipalityPointStore(_db.DatabasePath);

        await _points.SaveAsync(
        [
            new MunicipalityPoint { Number = "1506", Name = "Molde", Latitude = 62.737, Longitude = 7.159 },
            new MunicipalityPoint { Number = "1539", Name = "Rauma", Latitude = 62.567, Longitude = 7.687 },     // ~32 km
            new MunicipalityPoint { Number = "1563", Name = "Sunndal", Latitude = 62.675, Longitude = 8.564 },   // ~72 km
            new MunicipalityPoint { Number = "4601", Name = "Bergen", Latitude = 60.39, Longitude = 5.32 },
        ]);
        await _events.SaveAsync(
        [
            Tender("t-near", "Ny barnehage", "1506", "45214100"),
            Tender("t-edge", "Ny skole", "1539", "45214200"),     // 2 km outside a 30 km radius
            Tender("t-far", "Ny hall", "1563", "45212200"),       // far outside
            Tender("t-pipe", "Ny vannledning", "1506", "45231300"),
            Tender("t-bergen", "Ny sjukeheim", "4601", "45215200", county: "46"),
            Award("a-two", "914366240"),
            Award("a-two", "959870373"),
        ]);
    }

    public async ValueTask DisposeAsync()
    {
        await _db.DisposeAsync();
    }

    private static TriggerEvent Tender(string id, string title, string municipality, string cpv, string county = "15") => new()
    {
        Source = DataSources.Doffin, SourceId = id, Type = EventType.OpenTender, Title = title, CpvCodes = cpv,
        PublishedOn = Today.AddDays(-10), Deadline = Today.AddDays(20), MunicipalityNumber = municipality,
        CountyNumber = county, BuyerName = "Eksempel kommune", SourceUrl = $"https://www.doffin.no/notices/{id}",
    };

    private static TriggerEvent Award(string id, string winner) => new()
    {
        Source = DataSources.Doffin, SourceId = id, Type = EventType.ContractWon, Title = "Rammeavtale byggarbeid",
        CpvCodes = "45210000", PublishedOn = Today.AddDays(-5), MunicipalityNumber = "1506", CountyNumber = "15",
        ContractorOrgNumber = winner, ContractorName = $"Firma {winner}", BuyerName = "Eksempel kommune",
        SourceUrl = $"https://www.doffin.no/notices/{id}",
    };

    private async Task<List<ReviewRow>> Build(int sample = 0)
    {
        var overview = new EventOverview(_events, new OrganisationStore(_db.DatabasePath), _points);
        var molde = new ReviewPlace("Molde", new Depot("Storgata 1, 6413 MOLDE", "1506", MoldeCentre), 30);
        return await new ReviewSet(overview, _points).BuildAsync([molde], sample, seed: 1, Today);
    }

    [Fact]
    public async Task NearAndEdgeRows_AreInTheReview_FarRowsArent()
    {
        var ids = (await Build()).Select(r => r.Id).ToList();

        Assert.Contains("Doffin:t-near", ids);
        Assert.Contains("Doffin:t-edge", ids);
        Assert.DoesNotContain("Doffin:t-far", ids);
        Assert.DoesNotContain("Doffin:t-bergen", ids); // no national sample asked for
    }

    [Fact]
    public async Task EachRow_SaysWhatTheSearchDoesToday_PerRentalType()
    {
        var rows = await Build();

        var pipe = rows.Single(r => r.Id == "Doffin:t-pipe");
        Assert.Equal("hidden: WorkKindNotRented", pipe.Outcomes[RentalCategory.Scaffolding]); // civil works
        Assert.Equal("shown", pipe.Outcomes[RentalCategory.SiteHuts]);
        Assert.StartsWith("hidden: OutsideArea (", rows.Single(r => r.Id == "Doffin:t-edge").Outcomes[RentalCategory.Lifts]);
    }

    [Fact]
    public async Task AnAwardWithTwoWinners_IsOneRow_NamingBoth()
    {
        var award = Assert.Single(await Build(), r => r.Type == EventType.ContractWon);

        Assert.Equal("Firma 914366240, Firma 959870373", award.Winners);
    }

    [Fact]
    public async Task TheNationalSample_ComesFromOtherCounties()
    {
        var sampled = Assert.Single(await Build(sample: 5), r => r.ReviewPlaces == "Nasjonalt utvalg");

        Assert.Equal("Doffin:t-bergen", sampled.Id);
        Assert.Equal("shown", sampled.Outcomes[RentalCategory.Scaffolding]); // judged within its own county
    }
}
