using System.Net;
using System.Text.RegularExpressions;
using ProspectResearch.Core.Models;

namespace ProspectResearch.Core.Enrichment;

/// <summary>
/// Finds a company's website when Brønnøysund doesn't have one: it guesses likely .no addresses
/// from the company name, and only accepts a site if the company's org number appears on it.
/// Norwegian companies very often show "Org.nr 938 333 572" in their page footer, so this
/// confirms we found the right company and not a lookalike.
/// </summary>
public class WebsiteFinder
{
    // Legal-form words at the end of company names. They're not part of the web address.
    private static readonly string[] LegalForms = { "as", "asa", "nuf", "ans", "da", "sa", "ba", "enk" };

    // At most this many guesses per company, to keep the number of requests polite.
    private const int MaxGuesses = 4;

    private readonly PoliteWebClient _web;

    public WebsiteFinder(PoliteWebClient web)
    {
        _web = web;
    }

    /// <summary>
    /// Returns the address of the company's verified website, or null if none of the guesses worked.
    /// </summary>
    public async Task<string?> FindAsync(Company company)
    {
        foreach (var domain in GuessDomains(company.Name))
        {
            var page = await _web.GetPageAsync($"https://www.{domain}");
            if (page != null && OrgNumberAppearsIn(page.Html, company.OrgNumber))
            {
                return page.Url;
            }
        }

        return null;
    }

    /// <summary>
    /// Likely web addresses for a company name, best guess first. For "ACRO BYGG AS":
    /// "acrobygg.no", "acro-bygg.no", "acro.no".
    /// </summary>
    public static List<string> GuessDomains(string companyName)
    {
        var words = ToDomainWords(companyName);
        var guesses = new List<string>();
        if (words.Count == 0)
        {
            return guesses;
        }

        // All words together, and with hyphens between them.
        guesses.Add(string.Join("", words) + ".no");
        guesses.Add(string.Join("-", words) + ".no");

        // Many names add a word like "Norge" or "Entreprenør" that the website leaves out,
        // so also try the first two words, and the first word alone (if it's not too short to be unique).
        if (words.Count >= 3)
        {
            guesses.Add(words[0] + words[1] + ".no");
        }
        if (words.Count >= 2 && words[0].Length >= 4)
        {
            guesses.Add(words[0] + ".no");
        }

        // Distinct removes duplicates; Take keeps at most MaxGuesses.
        return guesses.Distinct().Take(MaxGuesses).ToList();
    }

    /// <summary>
    /// True if the org number appears in the page, written with or without spaces or dots
    /// ("938333572", "938 333 572", "938.333.572").
    /// </summary>
    public static bool OrgNumberAppearsIn(string html, string orgNumber)
    {
        // HtmlDecode turns codes like "&nbsp;" (a no-break space) into the real characters.
        var text = WebUtility.HtmlDecode(html);

        // Regex.Replace removes every space-like character and dot. "[\s. ]" means
        // "any whitespace, a dot, or a no-break space".
        var digitsTogether = Regex.Replace(text, @"[\s. ]", "");

        return digitsTogether.Contains(orgNumber);
    }

    // "BYGG & ANLEGG ØST AS" → ["bygg", "anlegg", "ost"]: lowercase, Norwegian letters
    // replaced the way web addresses usually write them, legal forms removed.
    private static List<string> ToDomainWords(string companyName)
    {
        var name = companyName.ToLowerInvariant()
            .Replace("æ", "ae")
            .Replace("ø", "o")
            .Replace("å", "a");

        // Split on anything that isn't a letter or digit ("\W" matches those, plus "_").
        var words = Regex.Split(name, @"[\W_]+")
            .Where(w => w != "")
            .ToList();

        // Remove legal forms from the end, e.g. "as" in "acro bygg as".
        while (words.Count > 0 && LegalForms.Contains(words[^1]))
        {
            words.RemoveAt(words.Count - 1); // [^1] means "the last item".
        }

        return words;
    }
}
