using ProspectResearch.Core.Collector;

namespace ProspectResearch.Api.Collector;

/// <summary>
/// Runs the event collector in the background while the API runs: once right after start, then every
/// few hours ("Collector:TedEveryHours" in appsettings.json, 6 by default). Searches then only read the
/// stored events (see PRODUCT_DIRECTION.md). Switch it off with "Collector:Enabled": false.
/// Like SearchWorker, it's only a "screen": all collecting logic is in Core's TedCollector.
/// </summary>
public class CollectorWorker : BackgroundService
{
    private readonly TedCollector _ted;
    private readonly ILogger<CollectorWorker> _logger;
    private readonly bool _enabled;
    private readonly TimeSpan _tedInterval;

    // ASP.NET Core hands in what the worker needs (dependency injection), including the settings.
    public CollectorWorker(TedCollector ted, IConfiguration configuration, ILogger<CollectorWorker> logger)
    {
        _ted = ted;
        _logger = logger;
        _enabled = configuration.GetValue("Collector:Enabled", true);

        // At least once an hour would be too often for TED; a wrong setting falls back to 6 hours.
        var hours = configuration.GetValue("Collector:TedEveryHours", 6);
        _tedInterval = TimeSpan.FromHours(hours >= 1 ? hours : 6);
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
        using var timer = new PeriodicTimer(_tedInterval);
        try
        {
            do
            {
                await CollectTedAsync(stoppingToken);
            }
            while (await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // The API is shutting down: stop quietly. What was saved so far stays saved.
        }
    }

    private async Task CollectTedAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Collecting from TED...");

        // Each month's line goes to the log, so a long first run (24 months) shows it's moving.
        var progress = new LogProgress(_logger);

        try
        {
            var summary = await _ted.CollectAsync(progress, stoppingToken);
            _logger.LogInformation("Collected {Summary}", summary);
        }
        // "when (...)" only catches while the API isn't shutting down; a shutdown's cancel goes up to ExecuteAsync.
        catch (Exception ex) when (!stoppingToken.IsCancellationRequested
                                   && ex is HttpRequestException or TaskCanceledException or InvalidOperationException)
        {
            // TED is down, too slow (a timeout is a TaskCanceledException) or refused us: expected now and then.
            // Try again at the next tick.
            _logger.LogWarning("Collecting from TED failed, trying again in {Hours} hours: {Message}", _tedInterval.TotalHours, ex.Message);
        }
        catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
        {
            // Anything else is a bug. Log every detail, but keep the worker running: an error that escaped
            // from here would stop the whole API.
            _logger.LogError(ex, "Collecting from TED crashed");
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
