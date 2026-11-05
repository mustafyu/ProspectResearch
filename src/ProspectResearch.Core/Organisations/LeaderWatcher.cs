using ProspectResearch.Core.Brreg;
using ProspectResearch.Core.Collector;
using ProspectResearch.Core.Events;
using ProspectResearch.Core.Models;

namespace ProspectResearch.Core.Organisations;

/// <summary>
/// Notices when a contractor we follow gets a new daglig leder, and saves a "Ny leder" event (E4).
/// "Follow" = every company in our events as a contractor (winners, job-ad employers, new companies) that
/// Brønnøysund says is a contractor (about 1,000; not all 70,000 contractors in Norway, decided 2026-11-05).
/// 1. A newly followed company: its current daglig leder is recorded (KnownLeaders), without an event.
/// 2. Brønnøysund's role change feed (about 3,000 organisations a day, any industry) is read from where the
///    last run stopped (FeedCursors); for followed companies in it, the daglig leder is read again, and if
///    the name is different, that's a "Ny leder" event.
/// Brønnøysund's "last changed" date alone isn't reliable (other role changes move it), hence the name
/// comparison. Runs after OrganisationUpdater (it needs to know who's a contractor).
/// </summary>
public class LeaderWatcher
{
    /// <summary>The name of the role change feed's cursor in FeedCursors.</summary>
    public const string FeedName = "brreg-roles";

    // A safety stop for reading the feed in one run: 200 pages of 500 = 100,000 changes, about a month.
    private const int MaxFeedPages = 200;

    private readonly BrregChangesClient _brreg;
    private readonly OrganisationStore _organisations;
    private readonly EventStore _events;
    private readonly FeedCursorStore _cursors;
    private readonly TimeProvider _time;
    private readonly TimeSpan _pauseBetweenLookups;

    /// <summary>Creates a watcher. The last two parameters are for tests: a pretend clock and no pause.</summary>
    /// <param name="pauseBetweenLookups">A short pause between role lookups, to be polite. Default: 0.1 second.</param>
    public LeaderWatcher(BrregChangesClient brreg, OrganisationStore organisations, EventStore events, FeedCursorStore cursors,
        TimeProvider? time = null, TimeSpan? pauseBetweenLookups = null)
    {
        _brreg = brreg;
        _organisations = organisations;
        _events = events;
        _cursors = cursors;
        _time = time ?? TimeProvider.System;
        _pauseBetweenLookups = pauseBetweenLookups ?? TimeSpan.FromSeconds(0.1);
    }

    /// <summary>
    /// Records the leaders of newly followed companies, reads the role change feed, and saves a "Ny leder"
    /// event for each followed company whose daglig leder changed. Errors from Brønnøysund
    /// (HttpRequestException) are passed on; the feed's cursor is only moved after the changes are saved.
    /// </summary>
    public async Task<LeaderWatchSummary> UpdateAsync(IProgress<string>? progress = null, CancellationToken cancellationToken = default)
    {
        var now = _time.GetUtcNow().UtcDateTime;
        var followed = await FollowedAsync();
        var leaders = await _organisations.GetLeadersAsync(followed);
        var summary = new LeaderWatchSummary { Followed = followed.Count };

        // 1. Newly followed companies: record who leads them now, no event.
        var newlyFollowed = followed.Where(org => !leaders.ContainsKey(org)).ToList();
        foreach (var orgNumber in newlyFollowed)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var current = await _brreg.GetCurrentLeaderAsync(orgNumber);
            leaders[orgNumber] = new KnownLeader { OrgNumber = orgNumber, Name = current?.Name, Since = current?.Since, CheckedAt = now };
            summary.Recorded++;
            await Task.Delay(_pauseBetweenLookups, cancellationToken);
        }
        await _organisations.SaveLeadersAsync(newlyFollowed.Select(org => leaders[org]).ToList());
        if (newlyFollowed.Count > 0)
        {
            progress?.Report($"Brønnøysund: recorded the daglig leder of {newlyFollowed.Count} newly followed companies");
        }

        // 2. The role change feed, from where the last run stopped (the first time: from now on).
        var cursor = new DateTimeOffset(await _cursors.GetAsync(FeedName) ?? now, TimeSpan.Zero);
        var changed = new HashSet<string>();
        for (var page = 0; page < MaxFeedPages; page++)
        {
            var changes = await _brreg.ReadRoleChangesAsync(cursor);
            summary.RoleChangesRead += changes.Count;
            changed.UnionWith(changes.Select(c => c.OrgNumber).Where(followed.Contains));
            if (changes.Count > 0)
            {
                cursor = changes[^1].Time; // read on after the last one
            }
            if (changes.Count < BrregChangesClient.RoleChangePageSize)
            {
                break;
            }
        }

        // Read the daglig leder again for the followed companies whose roles changed.
        var newLeaderEvents = new List<TriggerEvent>();
        var updatedLeaders = new List<KnownLeader>();
        var organisations = await _organisations.GetManyAsync(changed);
        foreach (var orgNumber in changed)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var current = await _brreg.GetCurrentLeaderAsync(orgNumber);
            var known = leaders[orgNumber];
            summary.Checked++;

            if (current != null && !SameName(known.Name, current.Name))
            {
                newLeaderEvents.Add(ToEvent(orgNumber, current, organisations.GetValueOrDefault(orgNumber), CollectionPlan.TodayInNorway(_time)));
                summary.NewLeaders++;
            }
            updatedLeaders.Add(new KnownLeader { OrgNumber = orgNumber, Name = current?.Name, Since = current?.Since, CheckedAt = now });
            await Task.Delay(_pauseBetweenLookups, cancellationToken);
        }

        // Save, then move the cursor: if saving fails, the next run reads these changes again.
        await _events.SaveAsync(newLeaderEvents);
        await _organisations.SaveLeadersAsync(updatedLeaders);
        await _cursors.SetAsync(FeedName, cursor.UtcDateTime);
        return summary;
    }

    /// <summary>
    /// The "Ny leder" event, e.g. "Ny daglig leder: KARI NORDMANN", dated when Brønnøysund registered the
    /// change (or today, if it doesn't say).
    /// </summary>
    public static TriggerEvent ToEvent(string orgNumber, CurrentLeader leader, Organisation? company, DateOnly today)
    {
        var since = leader.Since ?? today;
        return new TriggerEvent
        {
            Source = DataSources.Brreg,
            // One event per change: the company and the day of the change.
            SourceId = $"{orgNumber}/daglig-leder/{since:yyyy-MM-dd}",
            SourceUrl = BrregLinks.CompanyPage(orgNumber),
            Type = EventType.NewLeader,
            Title = $"Ny daglig leder: {leader.Name}",
            PublishedOn = since,
            BuyerName = "",
            ContractorOrgNumber = orgNumber,
            ContractorName = company?.Name,
            CountyNumber = company?.CountyNumber,
        };
    }

    // The companies we follow: in the events as a contractor, and a contractor (main unit) in Brønnøysund.
    private async Task<HashSet<string>> FollowedAsync()
    {
        var inEvents = await _events.ListContractorOrgNumbersAsync();
        var organisations = await _organisations.GetManyAsync(inEvents);
        return organisations.Values
            .Where(o => o is { Found: true, IsContractor: true, IsSubUnit: false })
            .Select(o => o.OrgNumber)
            .ToHashSet();
    }

    // "Kari  Nordmann" and "KARI NORDMANN" are the same name: compare without case and extra spaces.
    private static bool SameName(string? a, string? b)
    {
        static string Clean(string? name) => string.Join(" ", (name ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries)).ToUpperInvariant();
        return Clean(a) == Clean(b);
    }
}

/// <summary>What one LeaderWatcher run did, for the console and the API's log.</summary>
public class LeaderWatchSummary
{
    /// <summary>How many contractors are followed.</summary>
    public int Followed { get; init; }

    /// <summary>Newly followed companies whose daglig leder was recorded (no event).</summary>
    public int Recorded { get; set; }

    /// <summary>Lines read from Brønnøysund's role change feed (all of Norway).</summary>
    public int RoleChangesRead { get; set; }

    /// <summary>Followed companies whose roles changed, so their daglig leder was read again.</summary>
    public int Checked { get; set; }

    /// <summary>"Ny leder" events saved.</summary>
    public int NewLeaders { get; set; }

    public override string ToString()
    {
        return $"Brønnøysund leaders: {Followed} contractors followed, {Recorded} newly recorded, "
            + $"{RoleChangesRead} role changes read, {Checked} followed companies checked, {NewLeaders} new daglig leder";
    }
}
