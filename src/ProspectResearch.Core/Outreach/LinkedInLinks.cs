namespace ProspectResearch.Core.Outreach;

/// <summary>
/// Builds LinkedIn search links. We don't call LinkedIn, we only make a link
/// the salesperson can click to search for the person themselves.
/// </summary>
// "static" means you use it directly (LinkedInLinks.PeopleSearch(...))
// without creating one with "new" first. Good for helpers that keep no data.
public static class LinkedInLinks
{
    private const string PeopleSearchUrl = "https://www.linkedin.com/search/results/people/?keywords=";

    /// <summary>
    /// Link that searches LinkedIn for a person at a company, e.g. "Morten Raugstad ABC Bygg AS".
    /// If we don't know the person's name, it searches for people at the company instead.
    /// </summary>
    public static string PeopleSearch(string personName, string companyName)
    {
        var keywords = personName == "" ? companyName : $"{personName} {companyName}";

        // EscapeDataString turns spaces and ÆØÅ into web-safe characters (e.g. space → %20).
        return PeopleSearchUrl + Uri.EscapeDataString(keywords);
    }
}
