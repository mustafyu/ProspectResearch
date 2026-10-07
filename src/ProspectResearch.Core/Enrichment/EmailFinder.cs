using System.Net;
using System.Text.RegularExpressions;

namespace ProspectResearch.Core.Enrichment;

/// <summary>
/// Finds a general company email address (like post@firma.no) on the company's own website:
/// first on the homepage, then on its contact page.
///
/// It deliberately ignores personal addresses (like kari.nordmann@firma.no): those are personal
/// data under GDPR and markedsføringsloven §15, so we leave them out until there's a legal check.
/// </summary>
public class EmailFinder
{
    // The start of general company addresses, in order of preference. "post@" beats "info@".
    private static readonly string[] GeneralPrefixes =
    {
        "post", "firmapost", "postmottak", "kontakt", "kontor", "info", "mail", "epost", "office", "salg",
    };

    // A pattern for email addresses: some characters, "@", a domain, a dot, and at least two letters.
    private static readonly Regex EmailPattern = new(@"[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\.[A-Za-z]{2,}");

    // A pattern for links to a contact page: href="..." where the address contains "kontakt" or "contact".
    private static readonly Regex ContactLinkPattern = new(
        @"href\s*=\s*[""']([^""']*(?:kontakt|contact)[^""']*)[""']",
        RegexOptions.IgnoreCase);

    private readonly PoliteWebClient _web;

    public EmailFinder(PoliteWebClient web)
    {
        _web = web;
    }

    /// <summary>
    /// Returns a general email address found on the website, or null if there is none.
    /// </summary>
    public async Task<string?> FindGeneralEmailAsync(string website)
    {
        var homepage = await OpenHomepageAsync(website);
        if (homepage == null)
        {
            return null;
        }

        var email = PickGeneralEmail(homepage.Html);
        if (email != null)
        {
            return email;
        }

        // Not on the homepage: try the contact page, if the homepage links to one.
        var contactUrl = FindContactPageUrl(homepage);
        if (contactUrl == null)
        {
            return null;
        }

        var contactPage = await _web.GetPageAsync(contactUrl);
        return contactPage == null ? null : PickGeneralEmail(contactPage.Html);
    }

    /// <summary>
    /// Finds all email addresses in a page and returns the best general one, or null.
    /// </summary>
    public static string? PickGeneralEmail(string html)
    {
        // HtmlDecode turns codes like "&#64;" back into "@", which some sites use to hide addresses.
        var text = WebUtility.HtmlDecode(html);

        var emails = EmailPattern.Matches(text)
            .Select(match => match.Value.ToLowerInvariant())
            .Distinct()
            .ToList();

        // Go through the prefixes in order of preference and return the first address that matches one.
        foreach (var prefix in GeneralPrefixes)
        {
            var email = emails.FirstOrDefault(e => e.StartsWith(prefix + "@"));
            if (email != null)
            {
                return email;
            }
        }

        return null;
    }

    // Brønnøysund often stores websites without "https://" (e.g. "www.firma.no").
    // Try the secure https version first, then plain http for older sites.
    private async Task<WebPage?> OpenHomepageAsync(string website)
    {
        if (website.StartsWith("http://") || website.StartsWith("https://"))
        {
            return await _web.GetPageAsync(website);
        }

        return await _web.GetPageAsync("https://" + website)
            ?? await _web.GetPageAsync("http://" + website);
    }

    // Looks for a link to a contact page on the same website, and returns its full address.
    private static string? FindContactPageUrl(WebPage page)
    {
        var match = ContactLinkPattern.Match(page.Html);
        if (!match.Success)
        {
            return null;
        }

        // Groups[1] is the part inside the brackets in the pattern: the link address itself.
        var link = match.Groups[1].Value;

        // Links are often relative ("/kontakt"). Combine with the page's address to get the full one.
        var pageUri = new Uri(page.Url);
        if (!Uri.TryCreate(pageUri, link, out var contactUri))
        {
            return null;
        }

        // Only follow links that stay on the company's own site.
        return contactUri.Host == pageUri.Host ? contactUri.ToString() : null;
    }
}
