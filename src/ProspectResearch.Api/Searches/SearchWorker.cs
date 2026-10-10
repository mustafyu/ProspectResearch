using ProspectResearch.Core.Search;

namespace ProspectResearch.Api.Searches;

/// <summary>
/// Runs queued searches in the background, one at a time, for as long as the API is running.
/// One at a time keeps us polite to Brønnøysund and company websites, and keeps AI costs predictable.
/// </summary>
// ": BackgroundService" is ASP.NET Core's base class for work that runs alongside the web requests.
public class SearchWorker : BackgroundService
{
    private readonly SearchQueue _queue;
    private readonly ProspectSearchService _searchService;
    private readonly ILogger<SearchWorker> _logger;

    // ASP.NET Core creates the worker and hands in what it needs (dependency injection).
    // ILogger writes messages to the API's log (the terminal while developing).
    public SearchWorker(SearchQueue queue, ProspectSearchService searchService, ILogger<SearchWorker> logger)
    {
        _queue = queue;
        _searchService = searchService;
        _logger = logger;
    }

    // ASP.NET Core calls this once when the API starts. "stoppingToken" tells us when it's shutting down.
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var job in _queue.ReadAllAsync(stoppingToken))
        {
            await RunAsync(job);
        }
    }

    private async Task RunAsync(SearchJob job)
    {
        job.Status = SearchStatus.Running;
        _logger.LogInformation("Search {Id} started for municipality {Municipality}", job.Id, job.Options.MunicipalityNumber);

        try
        {
            // Every progress report from the search goes straight onto the job, where the website can read it.
            var progress = new JobProgress(job);
            job.Result = await _searchService.SearchAsync(job.Options, progress);
            job.Status = SearchStatus.Completed;
            _logger.LogInformation("Search {Id} completed with {Count} prospects", job.Id, job.Result.Prospects.Count);
        }
        catch (Exception ex) when (ex is SearchFailedException or ArgumentException)
        {
            // Expected problems (Brønnøysund down, bad options): their messages are written for the user.
            job.Error = ex.Message;
            job.Status = SearchStatus.Failed;
            _logger.LogWarning("Search {Id} failed: {Message}", job.Id, ex.Message);
        }
        catch (Exception ex)
        {
            // Anything else is a bug. Log every detail for us, but show the user a calm message.
            // Catching everything is right here: one broken search must not stop the worker for everyone.
            job.Error = "Something went wrong with this search. Please try again.";
            job.Status = SearchStatus.Failed;
            _logger.LogError(ex, "Search {Id} crashed", job.Id);
        }
    }

    // Passes progress reports straight to the job. (.NET's own Progress<T> class would also work,
    // but it delivers reports a moment later on another thread, so they could arrive out of order.)
    private class JobProgress : IProgress<SearchProgress>
    {
        private readonly SearchJob _job;

        public JobProgress(SearchJob job)
        {
            _job = job;
        }

        public void Report(SearchProgress value)
        {
            _job.Progress = value;
        }
    }
}
