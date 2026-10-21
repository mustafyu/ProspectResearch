using ProspectResearch.Core.History;
using ProspectResearch.Core.Search;

namespace ProspectResearch.Api.Searches;

/// <summary>
/// One search while it waits or runs: what to search for, how far it has come, and the result.
/// The background worker updates it while it runs; the website reads it to show live progress.
/// The search is also saved in the database (SearchHistory); once it's done, it's read from there.
/// </summary>
public class SearchJob
{
    // A Guid is a random, practically unique ID, e.g. "3f2b8c1e-...". Hard to guess, so one user
    // can't easily look at another user's search. The saved search in the database has the same ID.
    public Guid Id { get; } = Guid.NewGuid();

    public SearchOptions Options { get; }

    // The ID of the user who started the search. Only they may see it or download its results.
    public string OwnerUserId { get; }

    public DateTime CreatedAt { get; } = DateTime.UtcNow;

    // The same states as a saved search (Core's SearchStatus): Queued, Running, Completed, Failed.
    public SearchStatus Status { get; set; } = SearchStatus.Queued;

    public SearchProgress Progress { get; set; } = new() { Stage = "Waiting to start" };

    public SearchResult? Result { get; set; }

    public string? Error { get; set; }

    public SearchJob(SearchOptions options, string ownerUserId)
    {
        Options = options;
        OwnerUserId = ownerUserId;
    }

    /// <summary>True if this search belongs to the given user.</summary>
    public bool IsOwnedBy(string? userId)
    {
        return userId != null && userId == OwnerUserId;
    }
}
