using ProspectResearch.Core.Collector;

namespace ProspectResearch.Api.Collector;

/// <summary>
/// The event sources CollectorWorker runs, in two groups (see CollectorStep for the whole order):
/// TenderSources first (Doffin, TED: tenders and awards), then the Brønnøysund facts and Kartverket points
/// those need, then Openers (NAV's job ads, new companies), which are slower and matter less for the list.
/// Program.cs builds it, because only it knows which sources are switched on (Doffin needs its key).
/// </summary>
public record CollectorSources(IReadOnlyList<IEventCollector> TenderSources, IReadOnlyList<IEventCollector> Openers);
