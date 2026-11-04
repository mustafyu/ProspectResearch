using System.Globalization;
using System.Net;
using System.Net.Http.Json;

namespace ProspectResearch.Core.Ted;

/// <summary>
/// Talks to TED's search API (the EU's tender database) and fetches Norwegian construction notices:
/// tenders, awards and the other notice types; TedNoticeMapper decides which ones become events.
/// TED's API is open (no key). This is the only class that knows its web address and query language.
/// The collector (E1c) calls it every 6 hours, and once for the 24-month backfill.
/// </summary>
public class TedClient
{
    private const string SearchUrl = "https://api.ted.europa.eu/v3/notices/search";

    /// <summary>Notices per page (TED allows up to 250; 100 keeps each answer small).</summary>
    public const int PageSize = 100;

    /// <summary>
    /// A safety stop, so a wrong query can't page through TED for hours: 24 months of Norwegian construction
    /// notices is about 50 pages, so 150 pages (15,000 notices) means something is wrong.
    /// </summary>
    public const int MaxPages = 150;

    // The fields TED sends back for each notice (see TedNotice). Asking only for these keeps answers small.
    private static readonly string[] Fields =
    [
        "publication-number", "notice-type", "publication-date", "title-proc",
        "buyer-name", "organisation-identifier-buyer", "buyer-country-sub", "place-of-performance",
        "deadline-receipt-tender-date-lot",
        "estimated-value-proc", "estimated-value-cur-proc", "result-value-notice", "result-value-cur-notice",
        "total-value", "total-value-cur",
        "winner-identifier", "winner-name",
    ];

    // How long one request may take, and how long to wait before the 1st and 2nd retry.
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan[] RetryDelays = [TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(3)];

    // If TED says "too many requests, wait N seconds", we wait, but never longer than this.
    private static readonly TimeSpan MaxRetryAfter = TimeSpan.FromSeconds(60);

    private readonly HttpClient _http;
    private readonly TimeSpan _pauseBetweenPages;

    /// <summary>
    /// Creates a client. Both parameters are for tests: a fake HttpClient that answers without the internet,
    /// and no pause between pages. Normally leave them out.
    /// </summary>
    /// <param name="http">The HttpClient to send requests with. Default: a new one with a 30-second timeout.</param>
    /// <param name="pauseBetweenPages">How long to wait between pages, to be polite to TED. Default: 1 second.</param>
    public TedClient(HttpClient? http = null, TimeSpan? pauseBetweenPages = null)
    {
        _http = http ?? new HttpClient { Timeout = Timeout };
        _pauseBetweenPages = pauseBetweenPages ?? TimeSpan.FromSeconds(1);
    }

    /// <summary>
    /// The search query for Norwegian construction notices published between two dates (both included):
    /// the buyer is in Norway, and the notice has a construction code (CPV 45000000, which also matches
    /// every code under it, like 45310000 electrical work).
    /// </summary>
    public static string BuildQuery(DateOnly publishedFrom, DateOnly publishedTo)
    {
        // TED wants dates as yyyyMMdd. InvariantCulture: the same digits whatever language Windows uses.
        var from = publishedFrom.ToString("yyyyMMdd", CultureInfo.InvariantCulture);
        var to = publishedTo.ToString("yyyyMMdd", CultureInfo.InvariantCulture);
        return $"buyer-country=NOR AND classification-cpv=45000000 AND publication-date>={from} AND publication-date<={to}";
    }

    /// <summary>
    /// Fetches every Norwegian construction notice published between two dates (both included), page by page.
    /// Throws HttpRequestException if TED can't be reached or refuses the query (after retries), and
    /// InvalidOperationException if there are more than MaxPages pages.
    /// </summary>
    public async Task<List<TedNotice>> SearchConstructionNoticesAsync(
        DateOnly publishedFrom, DateOnly publishedTo, CancellationToken cancellationToken = default)
    {
        if (publishedTo < publishedFrom)
        {
            throw new ArgumentException("The end date is before the start date.", nameof(publishedTo));
        }

        var query = BuildQuery(publishedFrom, publishedTo);
        var notices = new List<TedNotice>();

        for (var page = 1; ; page++)
        {
            var request = new TedSearchRequest { Query = query, Fields = Fields, Limit = PageSize, Page = page };
            var answer = await PostWithRetryAsync(request, cancellationToken);
            notices.AddRange(answer.Notices);

            // A page that isn't full, or everything collected: that was the last page.
            if (answer.Notices.Count < PageSize || notices.Count >= answer.TotalNoticeCount)
            {
                return notices;
            }

            if (page == MaxPages)
            {
                throw new InvalidOperationException(
                    $"TED has {answer.TotalNoticeCount} notices for {query}: more than {MaxPages} pages. Ask for a shorter period.");
            }

            await Task.Delay(_pauseBetweenPages, cancellationToken);
        }
    }

    // Sends one page request. Retries a network error, a timeout, "too many requests" (429) or a server
    // error (5xx) twice; any other error answer (like 400 "bad query") is thrown straight away.
    private async Task<TedSearchResponse> PostWithRetryAsync(TedSearchRequest request, CancellationToken cancellationToken)
    {
        // A "for" loop with no end condition: the "return" or a thrown error is the only way out.
        for (var attempt = 0; ; attempt++)
        {
            var isLastAttempt = attempt == RetryDelays.Length;
            var delay = RetryDelays[Math.Min(attempt, RetryDelays.Length - 1)];

            try
            {
                // JsonContent turns our request object into a JSON body. A new one per attempt: a body can only be sent once.
                using var response = await _http.PostAsync(SearchUrl, JsonContent.Create(request), cancellationToken);

                if (response.IsSuccessStatusCode)
                {
                    return await response.Content.ReadFromJsonAsync<TedSearchResponse>(cancellationToken)
                        ?? throw new HttpRequestException("TED sent an empty answer.");
                }

                var isTemporary = response.StatusCode == HttpStatusCode.TooManyRequests || (int)response.StatusCode >= 500;
                if (!isTemporary || isLastAttempt)
                {
                    // Include the start of TED's answer: for a bad query it says what's wrong.
                    var body = await response.Content.ReadAsStringAsync(cancellationToken);
                    throw new HttpRequestException(
                        $"TED answered {(int)response.StatusCode}: {body[..Math.Min(body.Length, 300)]}", null, response.StatusCode);
                }

                // "Retry-After: 20" = TED asks us to wait 20 seconds. Respect it (up to MaxRetryAfter).
                if (response.Headers.RetryAfter?.Delta is { } retryAfter)
                {
                    delay = retryAfter < MaxRetryAfter ? retryAfter : MaxRetryAfter;
                }
            }
            catch (Exception ex) when ((ex is HttpRequestException { StatusCode: null } or TaskCanceledException)
                                       && !isLastAttempt && !cancellationToken.IsCancellationRequested)
            {
                // A network problem or timeout (not an error answer from TED, which has a StatusCode, and not
                // the caller cancelling), with attempts left: retry below.
            }

            await Task.Delay(delay, cancellationToken);
        }
    }
}
