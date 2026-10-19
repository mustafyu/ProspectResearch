using System.Collections.Concurrent;

namespace ProspectResearch.Api.Searches;

/// <summary>
/// Keeps track of all searches by their ID, in memory, so the website can ask about them.
/// Searches are forgotten after a while (and when the API restarts). Saving them for good
/// in the database comes later (W4, "My searches").
/// </summary>
public class SearchJobStore
{
    // How long a search is kept after it was started.
    private static readonly TimeSpan KeepFor = TimeSpan.FromHours(2);

    // Safe to use from many requests at once (the website asks, the worker updates).
    private readonly ConcurrentDictionary<Guid, SearchJob> _jobs = new();

    public void Add(SearchJob job)
    {
        RemoveOldJobs();
        _jobs[job.Id] = job;
    }

    /// <summary>Returns the search with this ID, or null if there's none (or it was forgotten).</summary>
    public SearchJob? Get(Guid id)
    {
        return _jobs.TryGetValue(id, out var job) ? job : null;
    }

    /// <summary>
    /// Returns the search with this ID only if it belongs to the given user, otherwise null.
    /// Someone else's search is treated exactly like a search that doesn't exist, so nobody can
    /// find out which search IDs exist.
    /// </summary>
    public SearchJob? GetOwnedBy(Guid id, string? userId)
    {
        var job = Get(id);
        return job != null && job.IsOwnedBy(userId) ? job : null;
    }

    // Removes searches started more than KeepFor ago, so memory doesn't keep growing.
    private void RemoveOldJobs()
    {
        var cutoff = DateTime.UtcNow - KeepFor;
        foreach (var job in _jobs.Values.Where(j => j.CreatedAt < cutoff))
        {
            _jobs.TryRemove(job.Id, out _); // "out _" means "I don't need the removed value".
        }
    }
}
