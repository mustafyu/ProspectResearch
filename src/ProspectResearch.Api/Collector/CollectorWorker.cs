using ProspectResearch.Core.Collector;
using ProspectResearch.Core.Geo;
using ProspectResearch.Core.Organisations;

namespace ProspectResearch.Api.Collector;

/// <summary>
/// Runs the event collectors (TED, Doffin, NAV, new companies) in the background while the API runs: once right after
/// start, then every few hours ("Collector:EveryHours" in appsettings.json, 6 by default). Searches then only
/// read the stored events (see PRODUCT_DIRECTION.md). Switch it off with "Collector:Enabled": false.
/// The sources run one after another; if one fails (e.g. Doffin is down), the others still run.
/// After them, MunicipalityPointUpdater fills in missing municipality points (Kartverket), OrganisationUpdater looks up the new winners and buyers in Brønnøysund, and LeaderWatcher
/// checks the followed contractors for a new daglig leder (it needs OrganisationUpdater's facts).
/// Like SearchWorker, it's only a "screen": all collecting logic is in Core's collectors.
/// </summary>
public class CollectorWorker : BackgroundService
{
    private readonly IReadOnlyList<IEventCollector> _collectors;
    private readonly OrganisationUpdater _organisations;
    private readonly LeaderWatcher _leaders;
    private readonly MunicipalityPointUpdater _points;
    private readonly ILogger<CollectorWorker> _logger;
    private readonly bool _enabled;
    private readonly TimeSpan _interval;

    // ASP.NET Core hands in what the worker needs (dependency injection): every registered IEventCollector
    // the OrganisationUpdater and the LeaderWatcher (see Program.cs), the settings and a logger.
    public CollectorWorker(IEnumerable<IEventCollector> collectors, OrganisationUpdater organisations, LeaderWatcher leaders,
        MunicipalityPointUpdater points, IConfiguration configuration, ILogger<CollectorWorker> logger)
    {
        _collectors = collectors.ToList();
        _organisations = organisations;
        _leaders = leaders;
        _points = points;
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
                foreach (var collector in _collectors)
                {
                    await RunStepAsync(collector.Source, progress => collector.CollectAsync(progress, stoppingToken), stoppingToken);
                }
                await RunStepAsync("Kartverket", progress => _points.UpdateAsync(progress, stoppingToken), stoppingToken);
                await RunStepAsync("Brønnøysund", progress => _organisations.UpdateAsync(progress, stoppingToken), stoppingToken);
                await RunStepAsync("Brønnøysund leaders", progress => _leaders.UpdateAsync(progress, stoppingToken), stoppingToken);
            }
            while (await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // The API is shutting down: stop quietly. What was saved so far stays saved.
        }
    }

    // Runs one step (a source, or the Brønnøysund lookups) and logs what it did. "step" is a function that
    // gets a progress reporter and returns the step's summary. "<TSummary>" (a generic type) lets it take
    // any kind of summary: CollectionSummary from a source, OrganisationUpdateSummary or LeaderWatchSummary.
    private async Task RunStepAsync<TSummary>(string source, Func<IProgress<string>, Task<TSummary>> step, CancellationToken stoppingToken)
    {
        _logger.LogInformation("Collecting from {Source}...", source);

        // Each progress line goes to the log, so a long first run (24 months) shows it's moving.
        var progress = new LogProgress(_logger);

        try
        {
            var summary = await step(progress);
            _logger.LogInformation("Collected {Summary}", summary);
        }
        // "when (...)" only catches while the API isn't shutting down; a shutdown's cancel goes up to ExecuteAsync.
        catch (Exception ex) when (!stoppingToken.IsCancellationRequested
                                   && ex is HttpRequestException or TaskCanceledException or InvalidOperationException)
        {
            // The source is down, too slow (a timeout is a TaskCanceledException) or refused us: expected now
            // and then. Try again at the next tick. (DoffinTooManyHitsException only gets here if a single
            // day has over 1,000 notices.)
            _logger.LogWarning("Collecting from {Source} failed, trying again in {Hours} hours: {Message}",
                source, _interval.TotalHours, ex.Message);
        }
        catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
        {
            // Anything else is a bug. Log every detail, but keep the worker running: an error that escaped
            // from here would stop the whole API.
            _logger.LogError(ex, "Collecting from {Source} crashed", source);
        }
    }

    // Writes each progress line to the log. (Like SearchWorker's JobProgress: reports arrive in order.)
    private class LogProgress(ILogger logger) : IProgress<string>
    {
        public void Report(string value)
        {
            logger.LogInformation("{Line}", value);
        }
    }
}
