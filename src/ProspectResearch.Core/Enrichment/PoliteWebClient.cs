using System.Collections.Concurrent;

namespace ProspectResearch.Core.Enrichment;

/// <summary>
/// A downloaded web page: the address it ended up at (after any redirects) and its HTML.
/// </summary>
public class WebPage
{
    public string Url { get; set; } = "";
    public string Html { get; set; } = "";
}

/// <summary>
/// Fetches public pages from company websites, politely:
/// - it says who we are (the User-Agent),
/// - it gives up quickly on slow sites,
/// - it follows each site's robots.txt (the site's rules for automated visitors),
/// - it never throws: a page that can't be fetched just comes back as null.
/// </summary>
public class PoliteWebClient
{
    private const string UserAgent = "ProspectResearchBot/0.1";

    private readonly HttpClient _http;

    // The robots.txt rules per website, so each site's robots.txt is only downloaded once.
    // Key: "https://www.firma.no", value: the paths we're not allowed to visit there.
    // A ConcurrentDictionary is safe to use from several searches at the same time (the web API shares one client).
    private readonly ConcurrentDictionary<string, List<string>> _disallowedPathsBySite = new();

    public PoliteWebClient()
    {
        _http = new HttpClient
        {
            // Give up on a site that hasn't answered within 8 seconds.
            Timeout = TimeSpan.FromSeconds(8),
            // Refuse pages over about 5 MB. Normal homepages are far smaller.
            MaxResponseContentBufferSize = 5_000_000,
        };
        _http.DefaultRequestHeaders.UserAgent.ParseAdd(UserAgent);
    }

    /// <summary>
    /// Downloads a web page. Returns null if robots.txt forbids it, the site doesn't answer,
    /// it answers with an error, or it isn't an HTML page.
    /// </summary>
    public async Task<WebPage?> GetPageAsync(string url)
    {
        // TryCreate checks that the text is a valid web address, without throwing if it isn't.
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri))
        {
            return null;
        }

        // "try" runs the code; if one of the listed errors happens, "catch" runs instead of crashing.
        // HttpRequestException = the site couldn't be reached or answered strangely.
        // TaskCanceledException = the site took longer than our timeout.
        try
        {
            if (!await IsAllowedAsync(uri))
            {
                return null;
            }

            using var response = await _http.GetAsync(uri);

            var contentType = response.Content.Headers.ContentType?.MediaType ?? "";
            if (!response.IsSuccessStatusCode || !contentType.Contains("html"))
            {
                return null;
            }

            return new WebPage
            {
                // Where we ended up, e.g. "https://firma.no/" after being redirected from "https://www.firma.no".
                Url = response.RequestMessage?.RequestUri?.ToString() ?? url,
                Html = await response.Content.ReadAsStringAsync(),
            };
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            return null;
        }
    }

    // Checks the site's robots.txt rules for this address.
    private async Task<bool> IsAllowedAsync(Uri uri)
    {
        // GetLeftPart(Authority) cuts the address down to the site: "https://www.firma.no".
        var site = uri.GetLeftPart(UriPartial.Authority);

        if (!_disallowedPathsBySite.TryGetValue(site, out var disallowedPaths))
        {
            disallowedPaths = await LoadDisallowedPathsAsync(site);
            _disallowedPathsBySite[site] = disallowedPaths;
        }

        // Not allowed if the page's path starts with any forbidden path, e.g. "/kontakt" under "/".
        return !disallowedPaths.Any(path => uri.AbsolutePath.StartsWith(path));
    }

    // Reads the "Disallow" rules that apply to all bots ("User-agent: *") or to us.
    // We keep it simple and careful: "Allow" exceptions are ignored, so we may skip a bit more than needed.
    private async Task<List<string>> LoadDisallowedPathsAsync(string site)
    {
        var disallowedPaths = new List<string>();

        string robotsText;
        try
        {
            robotsText = await _http.GetStringAsync(site + "/robots.txt");
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            return disallowedPaths; // No robots.txt (or no answer): the site has set no rules.
        }

        // robots.txt is made of groups: one or more "User-agent:" lines, then that group's rules.
        var groupAppliesToUs = false;
        var previousLineWasUserAgent = false;

        foreach (var rawLine in robotsText.Split('\n'))
        {
            // Remove comments (everything after #) and spaces.
            var line = rawLine.Split('#')[0].Trim();
            var colon = line.IndexOf(':');
            if (colon < 0)
            {
                continue;
            }

            // [..colon] means "the text before the colon", [(colon + 1)..] "the text after it".
            var field = line[..colon].Trim().ToLowerInvariant();
            var value = line[(colon + 1)..].Trim();

            if (field == "user-agent")
            {
                // A User-agent line after rules starts a new group.
                if (!previousLineWasUserAgent)
                {
                    groupAppliesToUs = false;
                }

                if (value == "*" || UserAgent.StartsWith(value, StringComparison.OrdinalIgnoreCase))
                {
                    groupAppliesToUs = true;
                }

                previousLineWasUserAgent = true;
            }
            else
            {
                if (field == "disallow" && groupAppliesToUs && value != "")
                {
                    disallowedPaths.Add(value);
                }

                previousLineWasUserAgent = false;
            }
        }

        return disallowedPaths;
    }
}
