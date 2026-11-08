using Microsoft.EntityFrameworkCore;
using ProspectResearch.Core.Data;

namespace ProspectResearch.Core.Collector;

/// <summary>
/// Saves when each collection step started and ended (the "CollectorRuns" table), and lists it for the search
/// page. The API's CollectorWorker and the console's "collect" command both call it. Like EventStore, every
/// method opens its own short-lived database connection. Takes a TimeProvider so tests can set the clock.
/// </summary>
public class CollectorRunStore
{
    private readonly DbContextOptions<ProspectDbContext> _options;
    private readonly TimeProvider _clock;

    // "string? databasePath = null" is optional: leave it out to use the default location.
    public CollectorRunStore(string? databasePath = null, TimeProvider? clock = null)
    {
        _options = ProspectDbContext.CreateOptions(databasePath);
        _clock = clock ?? TimeProvider.System;
    }

    /// <summary>Remembers that a step has started now.</summary>
    public async Task StartedAsync(string step)
    {
        using var db = new ProspectDbContext(_options);
        var run = await db.CollectorRuns.SingleOrDefaultAsync(r => r.Step == step);
        if (run == null)
        {
            db.CollectorRuns.Add(new CollectorRun { Step = step, StartedAt = Now() });
        }
        else
        {
            run.StartedAt = Now();
        }
        await db.SaveChangesAsync();
    }

    /// <summary>Remembers that a step has ended now, well (succeeded) or with an error.</summary>
    public async Task FinishedAsync(string step, bool succeeded)
    {
        using var db = new ProspectDbContext(_options);
        var now = Now();
        var run = await db.CollectorRuns.SingleOrDefaultAsync(r => r.Step == step);
        if (run == null)
        {
            // Ended without a saved start (it can't normally happen): count it as started now.
            run = new CollectorRun { Step = step, StartedAt = now };
            db.CollectorRuns.Add(run);
        }
        run.FinishedAt = now;
        if (succeeded)
        {
            run.SucceededAt = now;
        }
        await db.SaveChangesAsync();
    }

    /// <summary>Every step that has ever run, in CollectorStep's order (unknown steps last).</summary>
    public async Task<List<CollectorRun>> ListAsync()
    {
        using var db = new ProspectDbContext(_options);
        var runs = await db.CollectorRuns.AsNoTracking().ToListAsync();
        return runs.OrderBy(r => Position(r.Step)).ThenBy(r => r.Step).ToList();
    }

    // Where a step comes in Order; a step that isn't in it (IndexOf gives -1) goes last.
    private static int Position(string step)
    {
        var index = Order.IndexOf(step);
        return index >= 0 ? index : int.MaxValue;
    }

    // The order to list the steps in (the order they run in).
    private static readonly List<string> Order =
    [
        CollectorStep.Doffin, CollectorStep.Ted, CollectorStep.MunicipalityPoints, CollectorStep.Organisations,
        CollectorStep.TenderChecks, CollectorStep.Nav, CollectorStep.NewCompanies, CollectorStep.Leaders,
    ];

    // SQLite keeps times to the tick; whole milliseconds are plenty and compare reliably after a round trip.
    private DateTime Now()
    {
        var now = _clock.GetUtcNow().UtcDateTime;
        return now.AddTicks(-(now.Ticks % TimeSpan.TicksPerMillisecond));
    }
}
