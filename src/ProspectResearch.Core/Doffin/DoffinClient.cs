using System.Globalization;
using System.Net.Http.Json;
using ProspectResearch.Core.Http;

namespace ProspectResearch.Core.Doffin;

/// <summary>
/// Thrown when a period has more notices than Doffin lets one query page through (1,000). The collector
/// then asks for the period in smaller pieces (see DoffinCollector).
/// </summary>
public class DoffinTooManyHitsException(DateOnly from, DateOnly to, int hits)
    : Exception($"Doffin has {hits} notices issued {from:yyyy-MM-dd} – {to:yyyy-MM-dd}, more than one query can read ({DoffinClient.MaxHitsPerQuery}).")
{
    public DateOnly From { get; } = from;
    public DateOnly To { get; } = to;
}

/// <summary>
/// Talks to Doffin's Public API (Norway's tender database, including the small jobs TED doesn't have) and
/// fetches construction notices: tenders, awards and the other notice types; DoffinNoticeMapper decides
/// which ones become events. This is the only class that knows Doffin's web address and query parameters.
/// Doffin needs a key (the "Public API" product on DFØ's developer portal). It's sent in a header and never
/// written to logs, errors or files. Doffin allows 30 requests a minute, so we wait 2.1 seconds between
/// requests, and on "too many requests" (429) we wait as long as Doffin's Retry-After says.
/// </summary>
public class DoffinClient
{
    private const string SearchUrl = "https://api.doffin.no/public/v2/search";

    /// <summary>Notices per page (Doffin's maximum).</summary>
    public const int PageSize = 100;

    /// <summary>Doffin answers "Unable to access more than the top 1000 hits" beyond this many per query.</summary>
    public const int MaxHitsPerQuery = 1000;

    // How long one request may take. (Retries: see Http/RetryingRequests.)
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(30);

    private readonly HttpClient _http;
    private readonly string _apiKey;
    private readonly TimeSpan _minimumGap;
    private readonly TimeProvider _time;
    private DateTimeOffset _lastRequestAt = DateTimeOffset.MinValue;

    /// <summary>
    /// Creates a client. The last three parameters are for tests: a fake HttpClient that answers without the
    /// internet, no wait between requests, and a pretend clock. Normally leave them out.
    /// </summary>
    /// <param name="apiKey">The Doffin key, from the DOFFIN_API_KEY environment variable. Never print it.</param>
    /// <param name="http">The HttpClient to send requests with. Default: a new one with a 30-second timeout.</param>
    /// <param name="minimumGap">The shortest time between two requests. Default: 2.1 seconds (under 30 a minute).</param>
    /// <param name="time">The clock used to measure the gap. Default: the real clock.</param>
    public DoffinClient(string apiKey, HttpClient? http = null, TimeSpan? minimumGap = null, TimeProvider? time = null)
    {
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            throw new ArgumentException("A Doffin API key is needed (environment variable DOFFIN_API_KEY).", nameof(apiKey));
        }

        _apiKey = apiKey.Trim();
        _http = http ?? new HttpClient { Timeout = Timeout };
        _minimumGap = minimumGap ?? TimeSpan.FromSeconds(2.1);
        _time = time ?? TimeProvider.System;
    }

    /// <summary>
    /// The address for one page of construction notices (CPV 45000000, which also matches every code under it)
    /// issued between two days (both included). Doffin filters on the day the buyer sent the notice in.
    /// </summary>
    public static string SearchAddress(DateOnly issuedFrom, DateOnly issuedTo, int page)
    {
        // Doffin wants dates as yyyy-MM-dd. InvariantCulture: the same digits whatever language Windows uses.
        var from = issuedFrom.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        var to = issuedTo.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        return $"{SearchUrl}?cpvCode=45000000&issueDateFrom={from}&issueDateTo={to}&numHitsPerPage={PageSize}&page={page}";
    }

    /// <summary>
    /// Fetches every construction notice issued between two days (both included), page by page.
    /// Throws DoffinTooManyHitsException if there are more than Doffin lets one query read (ask for a shorter
    /// period), and HttpRequestException if Doffin can't be reached or refuses (e.g. 401 = wrong key).
    /// </summary>
    public async Task<List<DoffinNotice>> SearchConstructionNoticesAsync(
        DateOnly issuedFrom, DateOnly issuedTo, CancellationToken cancellationToken = default)
    {
        if (issuedTo < issuedFrom)
        {
            throw new ArgumentException("The end date is before the start date.", nameof(issuedTo));
        }

        var notices = new List<DoffinNotice>();
        for (var page = 1; ; page++)
        {
            var answer = await GetPageAsync(SearchAddress(issuedFrom, issuedTo, page), cancellationToken);

            // Check on the first page, before reading on: past 1,000 Doffin refuses, and we'd miss notices.
            if (page == 1 && answer.NumHitsTotal > MaxHitsPerQuery)
            {
                throw new DoffinTooManyHitsException(issuedFrom, issuedTo, answer.NumHitsTotal);
            }

            var hits = answer.Hits ?? [];
            notices.AddRange(hits);

            // A page that isn't full, or everything collected: that was the last page.
            if (hits.Count < PageSize || notices.Count >= answer.NumHitsTotal)
            {
                return notices;
            }
        }
    }

    // One page, after waiting until the last request is at least _minimumGap ago.
    private async Task<DoffinSearchResponse> GetPageAsync(string address, CancellationToken cancellationToken)
    {
        var wait = _lastRequestAt + _minimumGap - _time.GetUtcNow();
        if (wait > TimeSpan.Zero)
        {
            await Task.Delay(wait, cancellationToken);
        }
        _lastRequestAt = _time.GetUtcNow();

        using var response = await RetryingRequests.SendAsync(
            _http,
            () =>
            {
                var request = new HttpRequestMessage(HttpMethod.Get, address);
                // Doffin's key goes in this header (Azure API Management's name for it).
                request.Headers.Add("Ocp-Apim-Subscription-Key", _apiKey);
                return request;
            },
            "Doffin",
            cancellationToken);

        return await response.Content.ReadFromJsonAsync<DoffinSearchResponse>(cancellationToken)
            ?? throw new HttpRequestException("Doffin sent an empty answer.");
    }
}
