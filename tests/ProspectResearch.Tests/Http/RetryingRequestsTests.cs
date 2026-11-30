using System.Diagnostics;
using System.Net;
using ProspectResearch.Core.Http;

namespace ProspectResearch.Tests.Http;

/// <summary>
/// Tests for RetryingRequests, the retry and timeout handling the collector's API clients (TED, Doffin) share.
/// A pretend API (FakeApi, below) answers from a list, so no test touches the internet: temporary problems
/// (5xx, 429, network errors, timeouts) are retried twice, other errors are thrown at once, a very long
/// "Retry-After" makes it give up, the caller cancelling stops it, and error messages never hold the request
/// (whose headers can carry an API key). Most tests answer "Retry-After: 0" so they don't wait; the network
/// error and timeout tests really wait the 1 second the code uses.
/// </summary>
public class RetryingRequestsTests
{
    private const string Url = "https://api.example.test/search";

    // xUnit's "stop" signal for the running test, so a hanging request can be cancelled.
    private static CancellationToken Cancel => TestContext.Current.CancellationToken;

    // One answer of the pretend API: a status code, a body, and optionally "Retry-After" in seconds.
    private static Func<HttpResponseMessage> Answer(HttpStatusCode status, string body = "", int? retryAfterSeconds = null) => () =>
    {
        var response = new HttpResponseMessage(status) { Content = new StringContent(body) };
        if (retryAfterSeconds is { } seconds)
        {
            response.Headers.RetryAfter = new System.Net.Http.Headers.RetryConditionHeaderValue(TimeSpan.FromSeconds(seconds));
        }
        return response;
    };

    // A pretend network problem (no answer at all) and a pretend timeout.
    private static Func<HttpResponseMessage> NetworkError => () => throw new HttpRequestException("No such host");
    private static Func<HttpResponseMessage> Timeout => () => throw new TaskCanceledException("The request timed out");

    // Sends one request through RetryingRequests to the pretend API, as TED's client would.
    private static Task<HttpResponseMessage> Send(FakeApi api, CancellationToken? cancellationToken = null) =>
        RetryingRequests.SendAsync(new HttpClient(api), () => new HttpRequestMessage(HttpMethod.Get, Url), "TED",
            cancellationToken ?? Cancel);

    [Fact]
    public async Task ASuccessfulAnswer_IsReturned_AfterOneCall()
    {
        var api = new FakeApi(Answer(HttpStatusCode.OK, "results"));

        using var response = await Send(api);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(1, api.Calls);
    }

    [Fact]
    public async Task ServerErrors_AreRetried_WithAFreshRequestEachTime()
    {
        var api = new FakeApi(
            Answer(HttpStatusCode.ServiceUnavailable, retryAfterSeconds: 0),
            Answer(HttpStatusCode.ServiceUnavailable, retryAfterSeconds: 0),
            Answer(HttpStatusCode.OK));

        using var response = await Send(api);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(3, api.Calls);
        Assert.Equal(3, api.Requests.Distinct().Count()); // a request can only be sent once, so each try makes a new one
    }

    [Fact]
    public async Task ThreeServerErrorsInARow_GiveUp_WithTheStatusCode()
    {
        var api = new FakeApi(
            Answer(HttpStatusCode.ServiceUnavailable, "down", retryAfterSeconds: 0),
            Answer(HttpStatusCode.ServiceUnavailable, "down", retryAfterSeconds: 0),
            Answer(HttpStatusCode.ServiceUnavailable, "down for maintenance", retryAfterSeconds: 0));

        var error = await Assert.ThrowsAsync<HttpRequestException>(() => Send(api));

        Assert.Equal(HttpStatusCode.ServiceUnavailable, error.StatusCode);
        Assert.Equal("TED answered 503: down for maintenance", error.Message);
        Assert.Equal(3, api.Calls); // the first try and two retries
    }

    [Fact]
    public async Task ABadRequest_IsThrownAtOnce_WithTheStartOfTheAnswer()
    {
        var longAnswer = "Unknown field 'colour'. " + new string('x', 500);
        var api = new FakeApi(Answer(HttpStatusCode.BadRequest, longAnswer));

        var error = await Assert.ThrowsAsync<HttpRequestException>(() => Send(api));

        Assert.Equal(1, api.Calls); // asking again wouldn't change a bad query
        Assert.Equal(HttpStatusCode.BadRequest, error.StatusCode);
        Assert.StartsWith("TED answered 400: Unknown field 'colour'.", error.Message);
        Assert.Equal("TED answered 400: ".Length + 300, error.Message.Length); // the answer is cut to 300 characters
    }

    [Fact]
    public async Task TooManyRequests_WithAVeryLongRetryAfter_GivesUpUntilTheNextRun()
    {
        var api = new FakeApi(Answer(HttpStatusCode.TooManyRequests, retryAfterSeconds: 600));

        var error = await Assert.ThrowsAsync<HttpRequestException>(() => Send(api));

        Assert.Equal(1, api.Calls);
        Assert.Equal(HttpStatusCode.TooManyRequests, error.StatusCode);
        Assert.Contains("asked us to wait 600 seconds", error.Message);
    }

    [Fact]
    public async Task TooManyRequests_WaitsForRetryAfter_ThenTriesAgain()
    {
        var api = new FakeApi(Answer(HttpStatusCode.TooManyRequests, retryAfterSeconds: 1), Answer(HttpStatusCode.OK));
        var clock = Stopwatch.StartNew();

        using var response = await Send(api);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(2, api.Calls);
        Assert.True(clock.Elapsed >= TimeSpan.FromSeconds(0.9), $"waited only {clock.Elapsed.TotalSeconds:0.00} s");
    }

    [Fact]
    public async Task ANetworkError_IsRetried()
    {
        var api = new FakeApi(NetworkError, Answer(HttpStatusCode.OK));

        using var response = await Send(api);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(2, api.Calls);
    }

    [Fact]
    public async Task ATimeout_IsRetried()
    {
        var api = new FakeApi(Timeout, Answer(HttpStatusCode.OK));

        using var response = await Send(api);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(2, api.Calls);
    }

    [Fact]
    public async Task WhenTheCallerCancels_ItStops_WithoutRetrying()
    {
        using var cancelled = new CancellationTokenSource();
        await cancelled.CancelAsync();
        var api = new FakeApi(Answer(HttpStatusCode.OK));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => Send(api, cancelled.Token));

        Assert.True(api.Calls <= 1);
    }

    [Fact]
    public async Task AnError_NeverShowsTheRequest_SoTheApiKeyStaysSecret()
    {
        const string key = "secret-key-123";
        var api = new FakeApi(Answer(HttpStatusCode.Unauthorized, "Access denied"));
        HttpRequestMessage WithKey()
        {
            var request = new HttpRequestMessage(HttpMethod.Get, Url);
            request.Headers.Add("Ocp-Apim-Subscription-Key", key); // how Doffin's key is sent
            return request;
        }

        var error = await Assert.ThrowsAsync<HttpRequestException>(() =>
            RetryingRequests.SendAsync(new HttpClient(api), WithKey, "Doffin", Cancel));

        Assert.Equal("Doffin answered 401: Access denied", error.Message);
        Assert.DoesNotContain(key, error.ToString()); // not in the message, nor anywhere in the exception
    }

    /// <summary>
    /// A pretend API: an HttpMessageHandler (the part of HttpClient that really sends) that gives the answers
    /// from its list in order, one per call, and remembers the requests it got.
    /// </summary>
    private class FakeApi(params Func<HttpResponseMessage>[] answers) : HttpMessageHandler
    {
        public List<HttpRequestMessage> Requests { get; } = [];

        public int Calls => Requests.Count;

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            Requests.Add(request);
            if (Calls > answers.Length)
            {
                throw new InvalidOperationException($"The pretend API got call {Calls}, but only has {answers.Length} answers.");
            }
            return Task.FromResult(answers[Calls - 1]());
        }
    }
}
