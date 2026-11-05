namespace ProspectResearch.Core.Collector;

/// <summary>
/// When one collection step (see CollectorStep) last ran: one row in the "CollectorRuns" table. The search
/// page shows it ("Data: Doffin 5. nov. kl. 18:28 · NAV henter nå"), so an empty list during the first,
/// long run explains itself. All times are UTC. CollectorRunStore reads and saves it.
/// </summary>
public class CollectorRun
{
    /// <summary>Which step, e.g. "doffin" (CollectorStep). The key.</summary>
    public string Step { get; set; } = "";

    /// <summary>When the step last started.</summary>
    public DateTime StartedAt { get; set; }

    /// <summary>When the step last ended, well or not. Null while its first run is still going.</summary>
    public DateTime? FinishedAt { get; set; }

    /// <summary>When the step last ended well: what's in the database is from then. Null if it never did.</summary>
    public DateTime? SucceededAt { get; set; }

    /// <summary>
    /// True while the step runs: it started after it last ended. (If the program stops in the middle, this
    /// stays true until the step's next run, which is at most a few hours away.)
    /// </summary>
    public bool IsRunning => FinishedAt == null || StartedAt > FinishedAt;

    /// <summary>True if the step's last run ended with an error (then SucceededAt is from an earlier run).</summary>
    public bool LastRunFailed => !IsRunning && SucceededAt != FinishedAt;
}
