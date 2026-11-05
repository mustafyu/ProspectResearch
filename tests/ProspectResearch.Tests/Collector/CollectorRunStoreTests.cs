using ProspectResearch.Core.Collector;

namespace ProspectResearch.Tests.Collector;

/// <summary>
/// Tests for CollectorRunStore on a test database: a step is "running" between its start and end, a good end
/// moves SucceededAt, a failed end keeps the last good time and says it failed, and the list comes in the
/// order the steps run in.
/// </summary>
public class CollectorRunStoreTests : IAsyncLifetime
{
    private static readonly DateTimeOffset Start = new(2026, 11, 5, 17, 0, 0, TimeSpan.Zero);

    private TestDatabase _db = null!;

    public async ValueTask InitializeAsync()
    {
        _db = await TestDatabase.CreateAsync();
    }

    public async ValueTask DisposeAsync()
    {
        await _db.DisposeAsync();
    }

    // A store whose clock says "minutes" after Start.
    private CollectorRunStore At(int minutes) => new(_db.DatabasePath, CollectorTestHelpers.ClockAt(Start.AddMinutes(minutes)));

    private async Task<CollectorRun> Doffin() => (await At(0).ListAsync()).Single(r => r.Step == CollectorStep.Doffin);

    [Fact]
    public async Task AStartedStep_IsRunning_AndHasNoDataYet()
    {
        await At(0).StartedAsync(CollectorStep.Doffin);

        var run = await Doffin();

        Assert.True(run.IsRunning);
        Assert.Null(run.SucceededAt);
        Assert.False(run.LastRunFailed);
    }

    [Fact]
    public async Task AGoodEnd_SetsWhenTheDataIsFrom()
    {
        await At(0).StartedAsync(CollectorStep.Doffin);
        await At(4).FinishedAsync(CollectorStep.Doffin, succeeded: true);

        var run = await Doffin();

        Assert.False(run.IsRunning);
        Assert.False(run.LastRunFailed);
        Assert.Equal(Start.AddMinutes(4).UtcDateTime, run.SucceededAt);
        Assert.Equal(DateTimeKind.Utc, run.SucceededAt!.Value.Kind); // read back as UTC, so the website shows the right hour
    }

    [Fact]
    public async Task AFailedEnd_KeepsTheLastGoodTime_AndSaysItFailed()
    {
        await At(0).StartedAsync(CollectorStep.Doffin);
        await At(4).FinishedAsync(CollectorStep.Doffin, succeeded: true);
        await At(360).StartedAsync(CollectorStep.Doffin);
        await At(361).FinishedAsync(CollectorStep.Doffin, succeeded: false);

        var run = await Doffin();

        Assert.True(run.LastRunFailed);
        Assert.Equal(Start.AddMinutes(4).UtcDateTime, run.SucceededAt);
    }

    [Fact]
    public async Task ANewStart_IsRunningAgain()
    {
        await At(0).StartedAsync(CollectorStep.Doffin);
        await At(4).FinishedAsync(CollectorStep.Doffin, succeeded: true);
        await At(360).StartedAsync(CollectorStep.Doffin);

        Assert.True((await Doffin()).IsRunning);
    }

    [Fact]
    public async Task TheList_IsInTheOrderTheStepsRun()
    {
        await At(0).StartedAsync(CollectorStep.Leaders);
        await At(1).StartedAsync(CollectorStep.Nav);
        await At(2).StartedAsync(CollectorStep.Doffin);
        await At(3).StartedAsync(CollectorStep.Organisations);

        var steps = (await At(4).ListAsync()).Select(r => r.Step);

        Assert.Equal([CollectorStep.Doffin, CollectorStep.Organisations, CollectorStep.Nav, CollectorStep.Leaders], steps);
    }
}
