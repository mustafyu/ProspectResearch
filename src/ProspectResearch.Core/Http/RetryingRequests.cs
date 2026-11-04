using System.Net;

namespace ProspectResearch.Core.Http;

/// <summary>
/// Sends requests to the open-data APIs the collector reads (TED, Doffin), and retries temporary problems:
/// a network error, a timeout, "too many requests" (429) or a server error (5xx). Other error answers (like
/// 400 "bad query", 401 "wrong key" or 404 "not found") are thrown straight away: asking again wouldn't
/// change them. TedClient and DoffinClient both use it; each client still decides its own pause between
/// requests. (Brønnøysund has its own, older helper: Brreg/BrregHttp.)
/// </summary>
internal static class RetryingRequests
{
    // How long to wait before the 1st and 2nd retry, when the API doesn't say.
    private static readonly TimeSpan[] RetryDelays = [TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(3)];

    /// <summary>
    /// The longest "Retry-After" we wait for. If an API asks for more, we give up for now (the collector
    /// tries again at its next run) instead of hanging for many minutes.
    /// </summary>
    public static readonly TimeSpan MaxRetryAfter = TimeSpan.FromMinutes(2);

    /// <summary>
    /// Sends a request and returns the successful answer (the caller disposes it, e.g. with "using").
    /// Throws HttpRequestException (with the API's status code and the start of its answer) if it fails.
    /// </summary>
    /// <param name="http">The HttpClient to send with.</param>
    /// <param name="makeRequest">Makes a new request for each attempt: a request can only be sent once.</param>
    /// <param name="apiName">For error messages, e.g. "TED" → "TED answered 400: ...".</param>
    /// <param name="cancellationToken">Stops waiting when the caller cancels (e.g. the API shuts down).</param>
    public static async Task<HttpResponseMessage> SendAsync(
        HttpClient http, Func<HttpRequestMessage> makeRequest, string apiName, CancellationToken cancellationToken)
    {
        // A "for" loop with no end condition: the "return" or a thrown error is the only way out.
        for (var attempt = 0; ; attempt++)
        {
            var isLastAttempt = attempt == RetryDelays.Length;
            var delay = RetryDelays[Math.Min(attempt, RetryDelays.Length - 1)];

            try
            {
                using var request = makeRequest();
                var response = await http.SendAsync(request, cancellationToken);
                if (response.IsSuccessStatusCode)
                {
                    return response;
                }

                using (response)
                {
                    var isTemporary = response.StatusCode == HttpStatusCode.TooManyRequests || (int)response.StatusCode >= 500;
                    if (!isTemporary || isLastAttempt)
                    {
                        throw await ErrorFor(response, apiName, cancellationToken);
                    }

                    // "Retry-After: 20" = the API asks us to wait 20 seconds. We do, unless it asks for too long.
                    if (response.Headers.RetryAfter?.Delta is { } retryAfter)
                    {
                        if (retryAfter > MaxRetryAfter)
                        {
                            throw new HttpRequestException(
                                $"{apiName} asked us to wait {retryAfter.TotalSeconds:0} seconds; trying again at the next run.",
                                null, response.StatusCode);
                        }
                        delay = retryAfter;
                    }
                }
            }
            catch (Exception ex) when ((ex is HttpRequestException { StatusCode: null } or TaskCanceledException)
                                       && !isLastAttempt && !cancellationToken.IsCancellationRequested)
            {
                // A network problem or timeout (not an error answer, which has a StatusCode, and not the
                // caller cancelling), with attempts left: retry below.
            }

            await Task.Delay(delay, cancellationToken);
        }
    }

    // An error with the status code and the start of the API's answer: for a bad query it says what's wrong.
    // (Never the request itself: its headers can hold an API key.)
    private static async Task<HttpRequestException> ErrorFor(HttpResponseMessage response, string apiName, CancellationToken cancellationToken)
    {
        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        return new HttpRequestException(
            $"{apiName} answered {(int)response.StatusCode}: {body[..Math.Min(body.Length, 300)]}", null, response.StatusCode);
    }
}
