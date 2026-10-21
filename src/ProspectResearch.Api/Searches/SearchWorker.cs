using ProspectResearch.Core.History;
using ProspectResearch.Core.Search;

namespace ProspectResearch.Api.Searches;

/// <summary>
/// Runs queued searches in the background, one at a time, for as long as the API is running.
/// One at a time keeps us polite to Brønnøysund and company websites, and keeps AI costs predictable.
/// Each result (or error) is saved in the database, so the user can reopen it later for free.
/// </summary>
// ": BackgroundService" is ASP.NET Core's base class for work that runs alongside the web requests.
public class SearchWorker : BackgroundService
{
    private readonly SearchQueue _queue;
    private readonly SearchJobStore _store;
    private readonly SearchHistory _history;
    private readonly ProspectSearchService _searchService;
    private readonly ILogger<SearchWorker> _logger;

    // ASP.NET Core creates the worker and hands in what it needs (dependency injection).
    // ILogger writes messages to the API's log (the terminal while developing).
    public SearchWorker(
        SearchQueue queue,
        SearchJobStore store,
        SearchHistory history,
        ProspectSearchService searchService,
        ILogger<SearchWorker> logger)
    {
        _queue = queue;
        _store = store;
        _history = history;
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
            await _history.MarkRunningAsync(job.Id);

            // Every progress report from the search goes straight onto the job, where the website can read it.
            var result = await _searchService.SearchAsync(job.Options, new JobProgress(job));

            // Save first, then mark it as done: once it's done, the website reads it from the database.
            await _history.SaveResultAsync(job.Id, result);
            job.Result = result;
            job.Status = SearchStatus.Completed;
            _logger.LogInformation("Search {Id} completed with {Count} prospects", job.Id, result.Prospects.Count);
        }
        catch (Exception ex) when (ex is SearchFailedException or ArgumentException)
        {
            // Expected problems (Brønnøysund down, bad options): their messages are written for the user.
            _logger.LogWarning("Search {Id} failed: {Message}", job.Id, ex.Message);
            await FailAsync(job, ex.Message);
            return;
        }
        catch (Exception ex)
        {
            // Anything else is a bug. Log every detail for us, but show the user a calm message.
            // Catching everything is right here: one broken search must not stop the worker for everyone.
            _logger.LogError(ex, "Search {Id} crashed", job.Id);
            await FailAsync(job, "Something went wrong with this search. Please try again.");
            return;
        }

        // It's saved: from now on the website reads it from the database, so memory can let it go.
        _store.Remove(job.Id);
    }

    // Marks a search as failed, in memory and in the database.
    private async Task FailAsync(SearchJob job, string message)
    {
        job.Error = message;
        job.Status = SearchStatus.Failed;

        try
        {
            await _history.SaveFailureAsync(job.Id, message);
            _store.Remove(job.Id);
        }
        catch (Exception ex)
        {
            // The database didn't work either. Keep the job in memory, so the website can still show
            // the error for a while (see SearchJobStore). After a restart it's marked as interrupted.
            _logger.LogError(ex, "Couldn't save that search {Id} failed", job.Id);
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
