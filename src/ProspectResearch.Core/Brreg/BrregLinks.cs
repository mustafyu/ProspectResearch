namespace ProspectResearch.Core.Brreg;

/// <summary>
/// Builds links to Brønnøysund's public web pages, so anyone can check our facts with one click.
/// </summary>
public static class BrregLinks
{
    private const string CompanyPageUrl = "https://virksomhet.brreg.no/nb/oppslag/enheter/";

    /// <summary>
    /// The public page for one company, showing its registered details, e.g. employees and CEO.
    /// </summary>
    public static string CompanyPage(string orgNumber)
    {
        return CompanyPageUrl + Uri.EscapeDataString(orgNumber);
    }
}
