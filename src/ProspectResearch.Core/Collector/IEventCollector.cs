namespace ProspectResearch.Core.Collector;

/// <summary>
/// One source the collector reads into the TriggerEvents table (TedCollector, DoffinCollector, ...).
/// An "interface" is a promise of what a class can do, without saying how: the API's CollectorWorker and
/// the console's "collect" command run a list of these one after another, without knowing which source
/// each one reads. A new source (e.g. NAV job ads) only needs a new class with this shape.
/// </summary>
public interface IEventCollector
{
    /// <summary>The source's name, e.g. DataSources.Ted. Also used to pick one in "collect ted".</summary>
    string Source { get; }

    /// <summary>
    /// Fetches and saves everything new since the last run (or the last 24 months on the first run).
    /// Reports one line per month to "progress", if given. Errors from the source (HttpRequestException)
    /// are passed on; what was saved before them stays saved.
    /// </summary>
    Task<CollectionSummary> CollectAsync(IProgress<string>? progress = null, CancellationToken cancellationToken = default);
}
