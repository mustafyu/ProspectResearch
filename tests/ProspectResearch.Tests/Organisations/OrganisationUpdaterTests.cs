using ProspectResearch.Core.Brreg;
using ProspectResearch.Core.Events;
using ProspectResearch.Core.Models;
using ProspectResearch.Core.Organisations;
using ProspectResearch.Tests.Brreg;

namespace ProspectResearch.Tests.Organisations;

/// <summary>
/// Tests for OrganisationUpdater: it looks up every award winner and the buyers of events without a county,
/// saves them, skips them for a week, and asks again after that. Brønnøysund is pretend (FakeBrreg), the
/// database is a test one, and the clock is one the test moves forward.
/// </summary>
public class OrganisationUpdaterTests : IAsyncLifetime
{
    private const string Api = "/enhetsregisteret/api";

    private TestDatabase _db = null!;
    private EventStore _events = null!;
    private OrganisationStore _organisations = null!;
    private Clock _clock = null!;
    private FakeBrreg _brreg = null!;

    public async ValueTask InitializeAsync()
    {
        _db = await TestDatabase.CreateAsync();
        _clock = new Clock(new DateTimeOffset(2026, 11, 5, 12, 0, 0, TimeSpan.Zero));
        _events = new EventStore(_db.DatabasePath, _clock);
        _organisations = new OrganisationStore(_db.DatabasePath);

        // In the events: an award won by a contractor, and two tenders. Every buyer and winner is looked up
        // (a local buyer's municipality tells where the work is). FakeBrreg only knows the winner and one buyer.
        _brreg = new FakeBrreg()
            .Answer($"{Api}/enheter/914366240", FakeBrreg.Unit("914366240", "EKSEMPEL BYGG AS", "AS", "41.200", "3303", "KONGSBERG"))
            .Answer($"{Api}/underenheter?overordnetEnhet=914366240&size=1000&page=0", FakeBrreg.SubUnitPage(0, 1, "3303"))
            .Answer($"{Api}/enheter/964983003", FakeBrreg.Unit("964983003", "EKSEMPEL KOMMUNE", "KOMM", "84.110", "1563", "SUNNDAL"));
        await _events.SaveAsync(
        [
            new TriggerEvent { Source = DataSources.Doffin, SourceId = "2026-1", Type = EventType.ContractWon, PublishedOn = new DateOnly(2026, 11, 1),
                               CountyNumber = "15", BuyerOrgNumber = "940101808", ContractorOrgNumber = "914366240", ContractorName = "Eksempel Bygg AS" },
            new TriggerEvent { Source = DataSources.Doffin, SourceId = "2026-2", Type = EventType.OpenTender, PublishedOn = new DateOnly(2026, 11, 2),
                               CountyNumber = null, BuyerOrgNumber = "964983003" },
            new TriggerEvent { Source = DataSources.Doffin, SourceId = "2026-3", Type = EventType.OpenTender, PublishedOn = new DateOnly(2026, 11, 3),
                               CountyNumber = "46", BuyerOrgNumber = "971278374" },
            // A winner Brønnøysund doesn't know (FakeBrreg answers 404 for it).
            new TriggerEvent { Source = DataSources.Doffin, SourceId = "2026-4", Type = EventType.ContractWon, PublishedOn = new DateOnly(2026, 11, 4),
                               CountyNumber = "15", ContractorOrgNumber = "959870373", ContractorName = "Ukjent AS" },
        ]);
    }

    public async ValueTask DisposeAsync()
    {
        await _db.DisposeAsync();
    }

    // A pretend clock the test can move forward.
    private class Clock(DateTimeOffset now) : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = now;
        public override DateTimeOffset GetUtcNow() => Now;
    }

    private OrganisationUpdater Updater()
    {
        return new OrganisationUpdater(new BrregOrganisationClient(new HttpClient(_brreg)), _organisations, _events, _clock, TimeSpan.Zero);
    }

    [Fact]
    public async Task Update_LooksUpTheWinners_AndTheBuyersOfTendersAndAwards()
    {
        var summary = await Updater().UpdateAsync(cancellationToken: TestContext.Current.CancellationToken);

        // 2 winners + 3 buyers; FakeBrreg only knows the contractor and the municipality.
        Assert.Equal((5, 2, 3, 0), (summary.Due, summary.Found, summary.NotFound, summary.Failed));
        var saved = await _organisations.GetManyAsync(["914366240", "964983003", "959870373", "971278374", "940101808"]);
        Assert.Equal(["914366240", "940101808", "959870373", "964983003", "971278374"], saved.Keys.Order());
        Assert.Equal("33", saved["914366240"].SubUnitCounties);
        Assert.False(saved["959870373"].Found);
        Assert.Equal(_clock.Now.UtcDateTime, saved["964983003"].FetchedAt);
    }

    [Fact]
    public async Task Update_SkipsWhatWasLookedUpThisWeek_AndAsksAgainAfterAWeek()
    {
        await Updater().UpdateAsync(cancellationToken: TestContext.Current.CancellationToken);

        _clock.Now = _clock.Now.AddDays(3);
        var threeDaysLater = await Updater().UpdateAsync(cancellationToken: TestContext.Current.CancellationToken);

        _clock.Now = _clock.Now.AddDays(5); // 8 days after the first run
        var eightDaysLater = await Updater().UpdateAsync(cancellationToken: TestContext.Current.CancellationToken);

        Assert.Equal(0, threeDaysLater.Due);
        Assert.Equal(2, eightDaysLater.Due); // the two that were found; the unknown numbers wait a month
    }
}
