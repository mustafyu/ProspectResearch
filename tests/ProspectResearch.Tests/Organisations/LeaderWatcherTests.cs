using ProspectResearch.Core.Brreg;
using ProspectResearch.Core.Collector;
using ProspectResearch.Core.Events;
using ProspectResearch.Core.Models;
using ProspectResearch.Core.Organisations;
using ProspectResearch.Tests.Brreg;

namespace ProspectResearch.Tests.Organisations;

/// <summary>
/// Tests for LeaderWatcher: it only follows contractors that are in our events, records their daglig leder
/// the first time without an event, and saves a "Ny leder" event only when a followed company's daglig
/// leder has another name. Brønnøysund is pretend (FakeBrreg), the database a test one, the clock fixed.
/// </summary>
public class LeaderWatcherTests : IAsyncLifetime
{
    private const string Api = "/enhetsregisteret/api";
    private const string Contractor = "914366240";   // a builder that won a contract: followed
    private const string Supplier = "959870373";     // an equipment supplier that won a contract: not a contractor
    private const string FeedTime = "2026-11-04T11:00:00.000Z"; // the clock's "now": the first cursor

    private TestDatabase _db = null!;
    private EventStore _events = null!;
    private OrganisationStore _organisations = null!;
    private FeedCursorStore _cursors = null!;
    private readonly TimeProvider _clock = Collector.CollectorTestHelpers.Clock; // 4 November 2026, 11:00 UTC

    public async ValueTask InitializeAsync()
    {
        _db = await TestDatabase.CreateAsync();
        _events = new EventStore(_db.DatabasePath, _clock);
        _organisations = new OrganisationStore(_db.DatabasePath);
        _cursors = new FeedCursorStore(_db.DatabasePath);

        // Two winners in the events; Brønnøysund says only the first is a contractor.
        await _events.SaveAsync(
        [
            Award("2026-1", Contractor), Award("2026-2", Supplier),
        ]);
        await _organisations.SaveAsync(
        [
            new Organisation { OrgNumber = Contractor, Found = true, Name = "EKSEMPEL BYGG AS", IndustryCode = "41.000", CountyNumber = "15" },
            new Organisation { OrgNumber = Supplier, Found = true, Name = "UTSTYR AS", IndustryCode = "46.630", CountyNumber = "15" },
        ]);
    }

    public async ValueTask DisposeAsync()
    {
        await _db.DisposeAsync();
    }

    private static TriggerEvent Award(string id, string winner) => new()
    {
        Source = DataSources.Doffin, SourceId = id, Type = EventType.ContractWon, PublishedOn = new DateOnly(2026, 10, 1),
        ContractorOrgNumber = winner,
    };

    private LeaderWatcher WatcherFor(FakeBrreg brreg) =>
        new(new BrregChangesClient(new HttpClient(brreg)), _organisations, _events, _cursors, _clock, TimeSpan.Zero);

    // The role change feed after a time: these changes, then nothing more.
    private static FakeBrreg Feed(FakeBrreg brreg, string after, params (string, string)[] changes)
    {
        brreg.Answer($"{Api}/oppdateringer/roller?afterTime={after}&size=500", FakeBrreg.RoleChanges(changes));
        if (changes.Length > 0)
        {
            brreg.Answer($"{Api}/oppdateringer/roller?afterTime={changes[^1].Item2}&size=500", "[]");
        }
        return brreg;
    }

    [Fact]
    public async Task FirstRun_RecordsTheFollowedContractorsLeader_WithoutAnEvent()
    {
        var brreg = Feed(new FakeBrreg(), FeedTime)
            .Answer($"{Api}/enheter/{Contractor}/roller", FakeBrreg.Roles("KARI", "NORDMANN", "2022-01-05"));

        var summary = await WatcherFor(brreg).UpdateAsync(cancellationToken: TestContext.Current.CancellationToken);

        Assert.Equal((1, 1, 0), (summary.Followed, summary.Recorded, summary.NewLeaders)); // only the contractor
        Assert.Equal("KARI NORDMANN", (await _organisations.GetLeadersAsync([Contractor]))[Contractor].Name);
        Assert.DoesNotContain(brreg.Requests, path => path.Contains(Supplier)); // the supplier isn't followed
        Assert.DoesNotContain(await _events.ListPublishedSinceAsync(new DateOnly(2026, 1, 1)), e => e.Type == EventType.NewLeader);
    }

    [Fact]
    public async Task ANewName_InTheRoleFeed_GivesANyLederEvent()
    {
        // First run: Kari leads the company.
        await WatcherFor(Feed(new FakeBrreg(), FeedTime)
                .Answer($"{Api}/enheter/{Contractor}/roller", FakeBrreg.Roles("KARI", "NORDMANN", "2022-01-05")))
            .UpdateAsync(cancellationToken: TestContext.Current.CancellationToken);

        // Then the feed says its roles changed, and now Ola leads it.
        var brreg = Feed(new FakeBrreg(), FeedTime, (Contractor, "2026-11-04T12:00:00.000Z"))
            .Answer($"{Api}/enheter/{Contractor}/roller", FakeBrreg.Roles("OLA", "NORDMANN", "2026-11-04"));
        var summary = await WatcherFor(brreg).UpdateAsync(cancellationToken: TestContext.Current.CancellationToken);

        Assert.Equal((1, 1), (summary.Checked, summary.NewLeaders));
        var newLeader = Assert.Single(await _events.ListPublishedSinceAsync(new DateOnly(2026, 1, 1)), e => e.Type == EventType.NewLeader);
        Assert.Equal("Ny daglig leder: OLA NORDMANN", newLeader.Title);
        Assert.Equal((DataSources.Brreg, $"{Contractor}/daglig-leder/2026-11-04"), (newLeader.Source, newLeader.SourceId));
        Assert.Equal((new DateOnly(2026, 11, 4), "15", "EKSEMPEL BYGG AS"), (newLeader.PublishedOn, newLeader.CountyNumber, newLeader.ContractorName));
        Assert.Equal(new DateTime(2026, 11, 4, 12, 0, 0, DateTimeKind.Utc), await _cursors.GetAsync(LeaderWatcher.FeedName)); // read on from here
    }

    [Fact]
    public async Task OtherRoleChanges_WithTheSameLeader_GiveNoEvent()
    {
        await WatcherFor(Feed(new FakeBrreg(), FeedTime)
                .Answer($"{Api}/enheter/{Contractor}/roller", FakeBrreg.Roles("KARI", "NORDMANN", "2022-01-05")))
            .UpdateAsync(cancellationToken: TestContext.Current.CancellationToken);

        // A board change moves the roles in the feed, but Kari still leads the company (written another way).
        var brreg = Feed(new FakeBrreg(), FeedTime, (Contractor, "2026-11-04T12:00:00.000Z"), (Supplier, "2026-11-04T12:05:00.000Z"))
            .Answer($"{Api}/enheter/{Contractor}/roller", FakeBrreg.Roles("Kari", "Nordmann", "2026-11-04"));
        var summary = await WatcherFor(brreg).UpdateAsync(cancellationToken: TestContext.Current.CancellationToken);

        Assert.Equal((2, 1, 0), (summary.RoleChangesRead, summary.Checked, summary.NewLeaders)); // the supplier is skipped
    }
}
