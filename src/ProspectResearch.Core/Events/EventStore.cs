using Microsoft.EntityFrameworkCore;
using ProspectResearch.Core.Data;
using ProspectResearch.Core.Models;

namespace ProspectResearch.Core.Events;

/// <summary>
/// Saves the events the collector finds, and reads them back for searches.
/// Each source is read again and again (every 6 hours), so saving must never make duplicates: an event is
/// identified by its source, the source's ID and (for awards with several winners) the contractor. Seeing a
/// known event again updates it (e.g. a changed deadline) instead of adding a new row.
/// Like CompanyRepository, every method opens its own short-lived database connection, so one EventStore can be
/// shared by the whole app.
/// </summary>
public class EventStore
{
    private readonly DbContextOptions<ProspectDbContext> _options;
    private readonly TimeProvider _time;

    // "string? databasePath = null" is optional: leave it out to use the default location.
    // The TimeProvider is the clock; tests pass a pretend one. Leave it out to use the real clock.
    public EventStore(string? databasePath = null, TimeProvider? time = null)
    {
        _options = ProspectDbContext.CreateOptions(databasePath);
        _time = time ?? TimeProvider.System;
    }

    private ProspectDbContext CreateDb()
    {
        return new ProspectDbContext(_options);
    }

    /// <summary>
    /// Saves events from the sources. New ones are added; ones already saved are updated with the latest
    /// values, keeping when they were first seen. Org numbers are cleaned up (invalid ones become null).
    /// The same event twice in one call is saved once (the last one wins).
    /// Returns how many were added and how many were updated.
    /// </summary>
    public async Task<(int Added, int Updated)> SaveAsync(IEnumerable<TriggerEvent> events)
    {
        var now = _time.GetUtcNow().UtcDateTime;

        // Clean up first, then keep one event per identity: a dictionary with the identity as its key.
        var unique = new Dictionary<(string Source, string SourceId, string ContractorKey), TriggerEvent>();
        foreach (var e in events)
        {
            // Every source event has an ID: without one we can't tell events apart. That's a bug in the collector.
            if (string.IsNullOrWhiteSpace(e.Source) || string.IsNullOrWhiteSpace(e.SourceId))
            {
                throw new ArgumentException("Every event needs a Source and a SourceId.", nameof(events));
            }

            e.BuyerOrgNumber = OrgNumber.Normalise(e.BuyerOrgNumber);
            e.ContractorOrgNumber = OrgNumber.Normalise(e.ContractorOrgNumber);
            e.ContractorKey = ContractorKeyOf(e);
            unique[(e.Source, e.SourceId, e.ContractorKey)] = e;
        }

        using var db = CreateDb();
        var added = 0;
        var updated = 0;

        // One database query per source finds the events we already have.
        foreach (var source in unique.Values.GroupBy(e => e.Source))
        {
            var sourceIds = source.Select(e => e.SourceId).Distinct().ToList();
            var alreadySaved = await db.TriggerEvents
                .Where(e => e.Source == source.Key && sourceIds.Contains(e.SourceId))
                .ToDictionaryAsync(e => (e.Source, e.SourceId, e.ContractorKey));

            foreach (var e in source)
            {
                e.LastSeenAt = now;

                if (alreadySaved.TryGetValue((e.Source, e.SourceId, e.ContractorKey), out var saved))
                {
                    // Keep the saved row's own number and first-seen time; take every other value from the source.
                    e.Id = saved.Id;
                    e.FirstSeenAt = saved.FirstSeenAt;
                    db.Entry(saved).CurrentValues.SetValues(e);
                    updated++;
                }
                else
                {
                    e.Id = 0; // 0 = "new row": the database picks the number
                    e.FirstSeenAt = now;
                    db.TriggerEvents.Add(e);
                    added++;
                }
            }
        }

        // Nothing is written until here; then all changes are written together.
        await db.SaveChangesAsync();
        return (added, updated);
    }

    /// <summary>
    /// Events published on or after this day, newest first. Searches will filter further (region, type).
    /// </summary>
    public async Task<List<TriggerEvent>> ListPublishedSinceAsync(DateOnly since)
    {
        using var db = CreateDb();
        return await db.TriggerEvents
            .AsNoTracking()
            .Where(e => e.PublishedOn >= since)
            .OrderByDescending(e => e.PublishedOn)
            .ThenBy(e => e.Id)
            .ToListAsync();
    }

    /// <summary>
    /// The publication day of the newest saved event from one source (and of one type, if given), or null if
    /// none is saved yet. The collectors use it to know where to continue (see CollectionPlan).
    /// </summary>
    public async Task<DateOnly?> LatestPublishedOnAsync(string source, EventType? type = null)
    {
        using var db = CreateDb();
        // "(DateOnly?)" makes Max return null for an empty table, instead of throwing an error.
        return await db.TriggerEvents
            .Where(e => e.Source == source && (type == null || e.Type == type))
            .MaxAsync(e => (DateOnly?)e.PublishedOn);
    }

    /// <summary>
    /// The org numbers of every company in the events as a contractor (winners, job-ad employers, new
    /// companies): the companies LeaderWatcher follows, if Brønnøysund says they're contractors.
    /// </summary>
    public async Task<List<string>> ListContractorOrgNumbersAsync()
    {
        using var db = CreateDb();
        return await db.TriggerEvents
            .Where(e => e.ContractorOrgNumber != null && e.Type != EventType.NewLeader)
            .Select(e => e.ContractorOrgNumber!)
            .Distinct()
            .ToListAsync();
    }

    /// <summary>
    /// Saves who bid on award notices, replacing what was saved before for those notices (a notice read
    /// again replaces its bidders, never adds them twice). Org numbers are cleaned up like in SaveAsync.
    /// </summary>
    /// <param name="source">Which source, e.g. DataSources.Ted.</param>
    /// <param name="biddersByNotice">The source's notice ID → everyone who bid on it.</param>
    public async Task SaveBiddersAsync(string source, IReadOnlyDictionary<string, List<TenderBidder>> biddersByNotice)
    {
        if (biddersByNotice.Count == 0)
        {
            return;
        }

        using var db = CreateDb();
        var sourceIds = biddersByNotice.Keys.ToList();

        // Remove the old rows for these notices, then add the new ones; both are written together below.
        db.TenderBidders.RemoveRange(
            await db.TenderBidders.Where(b => b.Source == source && sourceIds.Contains(b.SourceId)).ToListAsync());

        foreach (var (sourceId, bidders) in biddersByNotice)
        {
            foreach (var bidder in bidders)
            {
                db.TenderBidders.Add(new TenderBidder
                {
                    Source = source,
                    SourceId = sourceId,
                    OrgNumber = OrgNumber.Normalise(bidder.OrgNumber),
                    Name = bidder.Name,
                    Won = bidder.Won,
                });
            }
        }

        await db.SaveChangesAsync();
    }

    /// <summary>The bidders saved for one notice (for tests and, later, "likely bidders").</summary>
    public async Task<List<TenderBidder>> ListBiddersAsync(string source, string sourceId)
    {
        using var db = CreateDb();
        return await db.TenderBidders
            .AsNoTracking()
            .Where(b => b.Source == source && b.SourceId == sourceId)
            .OrderBy(b => b.Id)
            .ToListAsync();
    }

    /// <summary>
    /// The org numbers Brønnøysund should be asked about (see OrganisationUpdater): every contractor in the
    /// events, and every buyer of a tender or award (a local buyer's address tells where the work is: the
    /// county if the source didn't give one, and the municipality for distances).
    /// </summary>
    public async Task<List<string>> ListOrgNumbersToLookUpAsync()
    {
        using var db = CreateDb();
        var winners = await db.TriggerEvents
            .Where(e => e.ContractorOrgNumber != null)
            .Select(e => e.ContractorOrgNumber!)
            .Distinct()
            .ToListAsync();
        var buyers = await db.TriggerEvents
            .Where(e => (e.Type == EventType.OpenTender || e.Type == EventType.ContractWon) && e.BuyerOrgNumber != null)
            .Select(e => e.BuyerOrgNumber!)
            .Distinct()
            .ToListAsync();
        return winners.Union(buyers).Order().ToList();
    }

    // Tells the winners of one award apart: the org number if there is one, otherwise the name
    // (upper case, so "Aursnes Bygg AS" and "AURSNES BYGG AS" are the same). Empty without a contractor.
    private static string ContractorKeyOf(TriggerEvent e)
    {
        return e.ContractorOrgNumber
            ?? e.ContractorName?.Trim().ToUpperInvariant()
            ?? "";
    }
}
