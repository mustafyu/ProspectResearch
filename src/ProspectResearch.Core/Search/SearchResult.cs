using ProspectResearch.Core.AI;
using ProspectResearch.Core.Models;

namespace ProspectResearch.Core.Search;

/// <summary>
/// What a search found: the ranked prospects, plus a few numbers about how the search went.
/// The service fills this in and the app decides how to show it (print it, put it on a web page, ...).
/// </summary>
public class SearchResult
{
    // Best prospects first.
    public List<Prospect> Prospects { get; set; } = new();

    // Details about the AI ranking (model, tokens, cost). Null if it didn't run.
    public AiRankingResult? AiRanking { get; set; }

    // Problems that didn't stop the search, e.g. one company's accounts couldn't be fetched.
    // Written for the user, so the app can show them as they are.
    public List<string> Warnings { get; } = new();

    // How many companies had recent contact info saved in our database (reused),
    // and how many we had to look up (Brønnøysund roles + their website).
    public int ContactInfoFromDatabase { get; set; }
    public int ContactInfoLookedUp { get; set; }

    // The same for accounts (revenue, profit).
    public int AccountsFromDatabase { get; set; }
    public int AccountsLookedUp { get; set; }

    // How many companies were new to the database, and how many were already there and got updated.
    public int CompaniesAdded { get; set; }
    public int CompaniesUpdated { get; set; }

    // Coverage: how many prospects have each kind of contact info.
    // "=>" makes these calculated from the prospects every time, so they're always correct.
    public int WithContactPerson => Prospects.Count(p => p.Company.ContactName != "");
    public int WithWebsite => Prospects.Count(p => p.Company.Website != "");
    public int WebsitesFoundOnWeb => Prospects.Count(p => p.Company.WebsiteSource == DataSources.WebsiteGuess);
    public int WithEmail => Prospects.Count(p => p.Company.Email != "");
    public int WithRevenue => Prospects.Count(p => p.Company.Revenue != null);
}
