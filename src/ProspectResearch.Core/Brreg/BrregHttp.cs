using System.Net;

namespace ProspectResearch.Core.Brreg;

/// <summary>
/// Sends requests to Brønnøysund's APIs, and retries a couple of times if it hiccups:
/// a network error, a timeout, a "server error" (5xx) or "too many requests" (429).
/// Other answers, like 404 "not found", are returned straight away: retrying wouldn't change them.
/// </summary>
internal static class BrregHttp
{
    // How long a request may take before we give up on it.
    public static readonly TimeSpan Timeout = TimeSpan.FromSeconds(30);

    // Wait 1 second before the first retry, and 3 seconds before the second.
    private static readonly TimeSpan[] RetryDelays = { TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(3) };

    /// <summary>
    /// Creates an HttpClient set up for Brønnøysund (with our timeout).
    /// </summary>
    public static HttpClient CreateClient()
    {
        return new HttpClient { Timeout = Timeout };
    }

    /// <summary>
    /// Sends a GET request, retrying temporary problems. If the last attempt also fails,
    /// its error is passed on to the caller.
    /// </summary>
    public static async Task<HttpResponseMessage> GetWithRetryAsync(HttpClient http, string url)
    {
        // A "for" loop with no end condition: the "return" or a passed-on error is the only way out.
        for (var attempt = 0; ; attempt++)
        {
            var isLastAttempt = attempt == RetryDelays.Length;

            try
            {
                var response = await http.GetAsync(url);
                if (!IsTemporaryError(response.StatusCode) || isLastAttempt)
                {
                    return response;
                }

                // A temporary error: throw this answer away before trying again.
                response.Dispose();
            }
            catch (Exception ex) when ((ex is HttpRequestException or TaskCanceledException) && !isLastAttempt)
            {
                // A network problem or timeout, and we have attempts left: retry below.
                // (On the last attempt, "when" is false, so the error is passed on instead.)
            }

            // Task.Delay waits without blocking the rest of the program.
            await Task.Delay(RetryDelays[attempt]);
        }
    }

    // 429 = "too many requests", 500 and up = "something went wrong on the server". Both are often temporary.
    private static bool IsTemporaryError(HttpStatusCode status)
    {
        return status == HttpStatusCode.TooManyRequests || (int)status >= 500;
    }
}
