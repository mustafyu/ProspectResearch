namespace ProspectResearch.Core.History;

/// <summary>
/// Where a search is: waiting, running, done or failed. A search is always in exactly one of these states.
/// Saved in the database as text ("Completed"), so the table is easy to read in a database viewer.
/// </summary>
// An "enum" is a fixed list of named values.
public enum SearchStatus
{
    Queued,     // waiting for its turn
    Running,    // being worked on now
    Completed,  // finished: the result is saved
    Failed,     // stopped with an error: the error message is saved
}
