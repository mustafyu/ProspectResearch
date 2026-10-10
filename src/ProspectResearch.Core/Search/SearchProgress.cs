namespace ProspectResearch.Core.Search;

/// <summary>
/// How far a running search has come, e.g. Stage = "Looking up contact info", Done = 12, Total = 30.
/// The search service reports these as it works, so an app can show a progress bar.
/// </summary>
public class SearchProgress
{
    // What the search is doing right now, written for the user.
    public string Stage { get; set; } = "";

    // How many items of this stage are finished, out of how many. Both 0 for stages without a count.
    public int Done { get; set; }
    public int Total { get; set; }
}
