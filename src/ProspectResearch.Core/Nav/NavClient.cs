using System.Net.Http.Headers;
using System.Net.Http.Json;
using ProspectResearch.Core.Http;

namespace ProspectResearch.Core.Nav;

/// <summary>
/// Talks to NAV's job ad feed (pam-stilling-feed.nav.no): reads the feed of every ad that changed since a
/// time, and fetches one ad's entry (only the entry has the employer's org number). This is the only class
/// that knows the feed's addresses.
/// The feed needs a token. Our own (from registering with NAV, see CLAUDE.md "Before launch") comes from the
/// NAV_API_TOKEN environment variable; without it, NAV's public token is fetched, which NAV says is for
/// experiments only. Tokens go in a header and are never written to logs, errors or files.
/// </summary>
public class NavClient
{
    private const string BaseUrl = "https://pam-stilling-feed.nav.no";

    /// <summary>A safety stop for the paging: 3 weeks of ads is about 45 pages of 1,000.</summary>
    public const int MaxPages = 300;

    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(30);

    private readonly HttpClient _http;
    private readonly TimeSpan _pauseBetweenRequests;
    private string? _token;

    /// <summary>
    /// Creates a client. The last two parameters are for tests: a fake HttpClient that answers without the
    /// internet, and no pause between requests. Normally leave them out.
    /// </summary>
    /// <param name="token">Our own NAV token (NAV_API_TOKEN), or null to use NAV's public test token.</param>
    /// <param name="http">The HttpClient to send requests with. Default: a new one with a 30-second timeout.</param>
    /// <param name="pauseBetweenRequests">How long to wait between requests, to be polite. Default: 0.25 seconds.</param>
    public NavClient(string? token = null, HttpClient? http = null, TimeSpan? pauseBetweenRequests = null)
    {
        _token = string.IsNullOrWhiteSpace(token) ? null : token.Trim();
        UsesPublicToken = _token == null;
        _http = http ?? new HttpClient { Timeout = Timeout };
        _pauseBetweenRequests = pauseBetweenRequests ?? TimeSpan.FromSeconds(0.25);
    }

    /// <summary>True when no own token was given, so NAV's public test token is used (fine for development only).</summary>
    public bool UsesPublicToken { get; }

    /// <summary>
    /// Every ad that changed since a time, oldest change first, page by page (the same ad can appear more
    /// than once if it changed more than once). Throws HttpRequestException if NAV can't be reached or refuses.
    /// </summary>
    public async Task<List<NavFeedItem>> ReadFeedAsync(DateTimeOffset changedSince, CancellationToken cancellationToken = default)
    {
        var token = await TokenAsync(cancellationToken);
        var items = new List<NavFeedItem>();
        var address = $"{BaseUrl}/api/v1/feed";

        for (var page = 0; page < MaxPages; page++)
        {
            using var response = await RetryingRequests.SendAsync(_http, () =>
            {
                var request = Request(address, token);
                // "If-Modified-Since" tells the feed where to start; without it, it starts in 2023.
                request.Headers.IfModifiedSince = changedSince;
                return request;
            }, "NAV", cancellationToken);
            var answer = await response.Content.ReadFromJsonAsync<NavFeedPage>(cancellationToken)
                ?? throw new HttpRequestException("NAV sent an empty feed page.");

            var pageItems = answer.Items ?? [];
            items.AddRange(pageItems);

            // The last page: no next address, or no items on this one.
            if (pageItems.Count == 0 || string.IsNullOrEmpty(answer.NextUrl))
            {
                return items;
            }

            address = BaseUrl + answer.NextUrl;
            await Task.Delay(_pauseBetweenRequests, cancellationToken);
        }

        throw new InvalidOperationException($"NAV's feed has more than {MaxPages} pages since {changedSince:yyyy-MM-dd}: ask for a shorter period.");
    }

    /// <summary>
    /// One ad's entry (after the polite pause), from a feed item's address like "/api/v1/feedentry/{uuid}".
    /// Throws HttpRequestException if NAV can't be reached (after retries).
    /// </summary>
    public async Task<NavAdEntry?> GetEntryAsync(string entryPath, CancellationToken cancellationToken = default)
    {
        await Task.Delay(_pauseBetweenRequests, cancellationToken);
        var token = await TokenAsync(cancellationToken);
        using var response = await RetryingRequests.SendAsync(_http, () => Request(BaseUrl + entryPath, token), "NAV", cancellationToken);
        return await response.Content.ReadFromJsonAsync<NavAdEntry>(cancellationToken);
    }

    // Our own token, or else NAV's public one, fetched once per client. The public token's page is a line of
    // text and then the token, which is a "JWT": three parts joined by dots.
    private async Task<string> TokenAsync(CancellationToken cancellationToken)
    {
        if (_token != null)
        {
            return _token;
        }

        using var response = await RetryingRequests.SendAsync(
            _http, () => new HttpRequestMessage(HttpMethod.Get, $"{BaseUrl}/api/publicToken"), "NAV", cancellationToken);
        var text = await response.Content.ReadAsStringAsync(cancellationToken);
        _token = text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).LastOrDefault(word => word.Count(c => c == '.') == 2)
            ?? throw new HttpRequestException("NAV's public token page didn't contain a token.");
        return _token;
    }

    private static HttpRequestMessage Request(string address, string token)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, address);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return request;
    }
}
