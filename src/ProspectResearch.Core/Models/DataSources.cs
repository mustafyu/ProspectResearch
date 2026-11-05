namespace ProspectResearch.Core.Models;

/// <summary>
/// Names for where our data comes from. Using these constants (instead of typing the text
/// in many places) keeps the wording identical everywhere it's shown.
/// </summary>
public static class DataSources
{
    public const string Brreg = "Brønnøysundregistrene";

    // The annual accounts register, also run by Brønnøysund.
    public const string BrregAccounts = "Regnskapsregisteret (Brønnøysundregistrene)";

    // We guessed the web address and confirmed it by finding the org number on the page.
    public const string WebsiteGuess = "Found on the web (org.nr verified on the site)";

    // Found on the company's own website, e.g. on its contact page.
    public const string CompanyWebsite = "Company website";

    // The EU's tender database (Tenders Electronic Daily): Norwegian tenders and awards above the EU threshold.
    public const string Ted = "TED";

    // Norway's national tender database, including the smaller jobs that TED doesn't have.
    public const string Doffin = "Doffin";

    // NAV's job ad feed (arbeidsplassen.nav.no): contractors that are hiring.
    public const string Nav = "NAV";
}
