namespace ProspectResearch.Core.Search;

/// <summary>
/// How far a running search has come, e.g. Step = "contactInfo", Done = 12, Total = 30.
/// The search service reports these as it works, so an app can show a progress bar.
/// </summary>
public class SearchProgress
{
    // A short code for the current step (one of SearchSteps below). Apps show their own text for it,
    // in their own language: the website looks it up in no.json / en.json.
    public string Step { get; set; } = "";

    // The same step as an English sentence, for apps that don't translate (e.g. the console app and logs).
    public string Stage { get; set; } = "";

    // How many items of this step are finished, out of how many. Both 0 for steps without a count.
    public int Done { get; set; }
    public int Total { get; set; }
}

/// <summary>The step codes a search goes through, in order.</summary>
public static class SearchSteps
{
    public const string FetchingCompanies = "fetchingCompanies";
    public const string ContactInfo = "contactInfo";
    public const string Accounts = "accounts";
    public const string Saving = "saving";
    public const string AiRanking = "aiRanking";
    public const string Done = "done";
}
