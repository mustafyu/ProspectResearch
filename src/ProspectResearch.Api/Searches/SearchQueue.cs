using System.Threading.Channels;

namespace ProspectResearch.Api.Searches;

/// <summary>
/// A queue of searches waiting to run. Web requests put searches in; the SearchWorker takes them out,
/// one at a time. A Channel is .NET's built-in, thread-safe queue made for exactly this.
/// </summary>
public class SearchQueue
{
    private readonly Channel<SearchJob> _channel = Channel.CreateUnbounded<SearchJob>();

    public void Enqueue(SearchJob job)
    {
        _channel.Writer.TryWrite(job);
    }

    /// <summary>
    /// Waits for searches and hands them out as they arrive, until the API shuts down.
    /// "IAsyncEnumerable" is a list whose items arrive over time; you loop over it with "await foreach".
    /// </summary>
    public IAsyncEnumerable<SearchJob> ReadAllAsync(CancellationToken cancellationToken)
    {
        return _channel.Reader.ReadAllAsync(cancellationToken);
    }
}
