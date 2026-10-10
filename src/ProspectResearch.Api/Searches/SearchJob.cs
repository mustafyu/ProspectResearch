using ProspectResearch.Core.Search;

namespace ProspectResearch.Api.Searches;

// An "enum" is a fixed list of named values. A search is always in exactly one of these states.
public enum SearchStatus
{
    Queued,     // waiting for its turn
    Running,    // being worked on now
    Completed,  // finished, Result is filled in
    Failed,     // stopped with an error, Error has a message for the user
}

/// <summary>
/// One search that the website asked for: what to search for, how far it has come, and the result.
/// The background worker updates it while it runs; the website reads it to show progress.
/// </summary>
public class SearchJob
{
    // A Guid is a random, practically unique ID, e.g. "3f2b8c1e-...". Hard to guess, so one user
    // can't easily look at another user's search.
    public Guid Id { get; } = Guid.NewGuid();

    public SearchOptions Options { get; }

    public DateTime CreatedAt { get; } = DateTime.UtcNow;

    public SearchStatus Status { get; set; } = SearchStatus.Queued;

    public SearchProgress Progress { get; set; } = new() { Stage = "Waiting to start" };

    public SearchResult? Result { get; set; }

    public string? Error { get; set; }

    public SearchJob(SearchOptions options)
    {
        Options = options;
    }
}
