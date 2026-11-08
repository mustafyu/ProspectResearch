using ProspectResearch.Core.Collector;
using ProspectResearch.Core.Geo;
using ProspectResearch.Core.Organisations;
using ProspectResearch.Core.Relevance;

namespace ProspectResearch.Api.Collector;

/// <summary>
/// Runs the event collectors in the background while the API runs: once right after start, then every few
/// hours ("Collector:EveryHours" in appsettings.json, 6 by default). Searches then only read the stored
/// events (see PRODUCT_DIRECTION.md). Switch it off with "Collector:Enabled": false.
/// The order (CollectorStep has the reasons):
///   1. the tender sources (Doffin, then TED),
///   2. MunicipalityPointUpdater (Kartverket) and OrganisationUpdater (Brønnøysund facts about the winners and
///      buyers), so distances, risk flags and the big contractor check work early in a first, long run; then
///      TenderChecker (the AI check of tenders the rules can't sort, E7c), if a Claude key is set,
///   3. the openers (NAV's job ads, new companies), then OrganisationUpdater again for their new names,
///   4. LeaderWatcher (new daglig leder; needs the facts).
/// Each step's start and end is saved (CollectorRunStore), and the search page shows it. If one step fails
/// (e.g. Doffin is down), the others still run. Like the endpoints, it's only a "screen": all collecting logic
/// is in Core.
/// </summary>
public class CollectorWorker : BackgroundService
{
    private readonly CollectorSources _sources;
    private readonly OrganisationUpdater _organisations;
    private readonly LeaderWatcher _leaders;
    private readonly MunicipalityPointUpdater _points;
    private readonly CollectorRunStore _runs;
    private readonly TenderChecker? _tenderChecker;
    private readonly ILogger<CollectorWorker> _logger;
    private readonly bool _enabled;
    private readonly TimeSpan _interval;

    // ASP.NET Core hands in what the worker needs (dependency injection): the sources, the updaters and the run
    // store (see Program.cs), the settings and a logger. "tenderChecker = null" means optional: Program.cs only
    // registers it when ANTHROPIC_API_KEY is set, and then ASP.NET Core hands it in.
    public CollectorWorker(CollectorSources sources, OrganisationUpdater organisations, LeaderWatcher leaders,
        MunicipalityPointUpdater points, CollectorRunStore runs, IConfiguration configuration, ILogger<CollectorWorker> logger,
        TenderChecker? tenderChecker = null)
    {
        _tenderChecker = tenderChecker;
        _sources = sources;
        _organisations = organisations;
        _leaders = leaders;
        _points = points;
        _runs = runs;
        _logger = logger;
        _enabled = configuration.GetValue("Collector:Enabled", true);

        // At least once an hour would be too often for the sources; a wrong setting falls back to 6 hours.
        var hours = configuration.GetValue("Collector:EveryHours", 6);
        _interval = TimeSpan.FromHours(hours >= 1 ? hours : 6);
    }

    // ASP.NET Core calls this once when the API starts. "stoppingToken" tells us when it's shutting down.
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_enabled)
        {
            _logger.LogInformation("The collector is switched off (Collector:Enabled = false).");
            return;
        }

        // A PeriodicTimer "ticks" every interval. The do-while runs once at once, then after every tick.
        using var timer = new PeriodicTimer(_interval);
        try
        {
            do
            {
                await RunOnceAsync(stoppingToken);
            }
            while (await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // The API is shutting down: stop quietly. What was saved so far stays saved.
        }
    }

    // One whole collection run, in the order described above.
    private async Task RunOnceAsync(CancellationToken stoppingToken)
    {
        foreach (var source in _sources.TenderSources)
        {
            await RunStepAsync(CollectorStep.Of(source), progress => source.CollectAsync(progress, stoppingToken), stoppingToken);
        }
        await RunStepAsync(CollectorStep.MunicipalityPoints, progress => _points.UpdateAsync(progress, stoppingToken), stoppingToken);
        await RunStepAsync(CollectorStep.Organisations, progress => _organisations.UpdateAsync(progress, stoppingToken), stoppingToken);
        if (_tenderChecker != null)
        {
            await RunStepAsync(CollectorStep.TenderChecks, progress => _tenderChecker.CheckAsync(progress, cancellationToken: stoppingToken), stoppingToken);
        }

        foreach (var source in _sources.Openers)
        {
            await RunStepAsync(CollectorStep.Of(source), progress => source.CollectAsync(progress, stoppingToken), stoppingToken);
        }
        // Only the job ads' and new companies' names that are new since the first round: quick.
        await RunStepAsync(CollectorStep.Organisations, progress => _organisations.UpdateAsync(progress, stoppingToken), stoppingToken);
        await RunStepAsync(CollectorStep.Leaders, progress => _leaders.UpdateAsync(progress, stoppingToken), stoppingToken);
    }

    // Runs one step and logs what it did; saves when it started and ended. "step" is a function that gets a
    // progress reporter and returns the step's summary. "<TSummary>" (a generic type) lets it take any kind of
    // summary: CollectionSummary from a source, OrganisationUpdateSummary, LeaderWatchSummary or a number.
    private async Task RunStepAsync<TSummary>(string stepCode, Func<IProgress<string>, Task<TSummary>> step, CancellationToken stoppingToken)
    {
        _logger.LogInformation("Collecting: {Step}...", stepCode);

        // Each progress line goes to the log, so a long first run (24 months) shows it's moving.
        var progress = new LogProgress(_logger);
        var succeeded = false;

        try
        {
            await _runs.StartedAsync(stepCode);
            var summary = await step(progress);
            succeeded = true;
            _logger.LogInformation("Collected ({Step}): {Summary}", stepCode, summary);
        }
        // "when (...)" only catches while the API isn't shutting down; a shutdown's cancel goes up to ExecuteAsync.
        catch (Exception ex) when (!stoppingToken.IsCancellationRequested
                                   && ex is HttpRequestException or TaskCanceledException or InvalidOperationException)
        {
            // The source is down, too slow (a timeout is a TaskCanceledException) or refused us: expected now
            // and then. Try again at the next tick. (DoffinTooManyHitsException only gets here if a single
            // day has over 1,000 notices.)
            _logger.LogWarning("Collecting ({Step}) failed, trying again in {Hours} hours: {Message}",
                stepCode, _interval.TotalHours, ex.Message);
        }
        catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
        {
            // Anything else is a bug. Log every detail, but keep the worker running: an error that escaped
            // from here would stop the whole API.
            _logger.LogError(ex, "Collecting ({Step}) crashed", stepCode);
        }

        // Save how it ended (not when the API is shutting down: then the step simply counts as cut off).
        if (!stoppingToken.IsCancellationRequested)
        {
            await SaveFinishedAsync(stepCode, succeeded);
        }
    }

    // Saving the end must never stop the worker (e.g. the database is locked for a moment): log it instead.
    private async Task SaveFinishedAsync(string stepCode, bool succeeded)
    {
        try
        {
            await _runs.FinishedAsync(stepCode, succeeded);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Couldn't save the end of the step {Step}", stepCode);
        }
    }

    // Writes each progress line to the log, in order.
    private class LogProgress(ILogger logger) : IProgress<string>
    {
        public void Report(string value)
        {
            logger.LogInformation("{Line}", value);
        }
    }
}
