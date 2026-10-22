using System.Collections.Concurrent;
using ProspectResearch.Core.History;

namespace ProspectResearch.Api.Searches;

/// <summary>
/// Keeps the searches that are waiting or running, in memory, so the website can follow their live progress.
/// When a search is done and saved in the database, the worker removes it from here; from then on it's read
/// from the database (SearchHistory). As a safety net, anything older than 2 hours is forgotten too.
/// </summary>
public class SearchJobStore
{
    // How long a search is kept at most, e.g. one that failed and couldn't be saved.
    private static readonly TimeSpan KeepFor = TimeSpan.FromHours(2);

    // Safe to use from many requests at once (the website asks, the worker updates).
    private readonly ConcurrentDictionary<Guid, SearchJob> _jobs = new();

    public void Add(SearchJob job)
    {
        RemoveOldJobs();
        _jobs[job.Id] = job;
    }

    /// <summary>Forgets a search (once it's saved in the database).</summary>
    public void Remove(Guid id)
    {
        _jobs.TryRemove(id, out _); // "out _" means "I don't need the removed value".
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

    /// <summary>How many of this user's searches are waiting or running right now.</summary>
    public int CountActiveFor(string userId)
    {
        return _jobs.Values.Count(j =>
            j.IsOwnedBy(userId) && (j.Status == SearchStatus.Queued || j.Status == SearchStatus.Running));
    }

    // Removes searches started more than KeepFor ago, so memory doesn't keep growing.
    private void RemoveOldJobs()
    {
        var cutoff = DateTime.UtcNow - KeepFor;
        foreach (var job in _jobs.Values.Where(j => j.CreatedAt < cutoff))
        {
            Remove(job.Id);
        }
    }
}
