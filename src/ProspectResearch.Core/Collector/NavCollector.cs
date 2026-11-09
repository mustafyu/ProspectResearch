using ProspectResearch.Core.Brreg;
using ProspectResearch.Core.Events;
using ProspectResearch.Core.Models;
using ProspectResearch.Core.Nav;
using ProspectResearch.Core.Organisations;

namespace ProspectResearch.Core.Collector;

/// <summary>
/// Collects job ads from contractors ("lyser ut stilling") from NAV's feed into the TriggerEvents table.
/// The feed lists every ad in Norway (about 7,300 a week), but only names the business: the org number is
/// in each ad's own entry. So for every ad not checked before (SeenJobAdStore), it fetches the entry, looks
/// the employer up in Brønnøysund (once per employer, kept in the Organisations table), and keeps the ad
/// only if the employer is a contractor (industry 41/42/43). A job ad only counts as recent for about three
/// weeks, so the first run reads 3 weeks back (about 21,000 ads, 1–1.5 hours); later runs continue from
/// where the last one got to (about 1,000 new ads a day).
/// </summary>
public class NavCollector : IEventCollector
{
    /// <summary>How far back the first run reads.</summary>
    public static readonly TimeSpan Window = TimeSpan.FromDays(21);

    /// <summary>How old an employer's Brønnøysund facts may be before they're looked up again.</summary>
    public static readonly TimeSpan EmployerFactsFor = TimeSpan.FromDays(30);

    // Save (and report progress) every this many ads, so a stopped run keeps what it found.
    private const int SaveEvery = 100;

    private readonly NavClient _nav;
    private readonly BrregOrganisationClient _brreg;
    private readonly EventStore _events;
    private readonly OrganisationStore _organisations;
    private readonly SeenJobAdStore _seen;
    private readonly TimeProvider _time;
    private readonly bool _fromScratch;

    // The TimeProvider is the clock; tests pass a pretend one. Leave it out to use the real clock.
    // "fromScratch" reads the whole 3 weeks again and fetches every open ad again, also the ones already checked
    // (E7e: so ads collected before get their occupation code; about 30 minutes).
    public NavCollector(NavClient nav, BrregOrganisationClient brreg, EventStore events, OrganisationStore organisations,
        SeenJobAdStore seen, TimeProvider? time = null, bool fromScratch = false)
    {
        _nav = nav;
        _brreg = brreg;
        _events = events;
        _organisations = organisations;
        _seen = seen;
        _time = time ?? TimeProvider.System;
        _fromScratch = fromScratch;
    }

    /// <inheritdoc />
    public string Source => DataSources.Nav;

    /// <inheritdoc />
    public async Task<CollectionSummary> CollectAsync(IProgress<string>? progress = null, CancellationToken cancellationToken = default)
    {
        var now = _time.GetUtcNow();
        var since = await StartAsync(now);
        var summary = new CollectionSummary { Source = Source, From = DateOnly.FromDateTime(since.UtcDateTime), To = DateOnly.FromDateTime(now.UtcDateTime) };

        // The feed has a line per change; keep each ad's newest line, and only ads that are open now.
        var items = await _nav.ReadFeedAsync(since, cancellationToken);
        var open = items
            .Where(item => !string.IsNullOrEmpty(item.Id) && !string.IsNullOrEmpty(item.Url))
            .GroupBy(item => item.Id!)
            .Select(changes => changes.MaxBy(item => item.DateModified)!)
            .Where(item => item.Summary?.Status == "ACTIVE")
            .ToList();
        var seen = await _seen.WhichAreSeenAsync(open.Select(item => item.Id!));
        var toCheck = _fromScratch ? open : open.Where(item => !seen.Contains(item.Id!)).ToList();
        progress?.Report($"{Source}: {open.Count} open ads changed since {since:yyyy-MM-dd HH:mm} UTC, {toCheck.Count} not checked before");

        var batch = new Batch();
        var employers = new Dictionary<string, Organisation>(); // looked up during this run
        foreach (var item in toCheck)
        {
            cancellationToken.ThrowIfCancellationRequested();
            await CheckAsync(item, employers, batch, summary, cancellationToken);

            if (batch.Count >= SaveEvery)
            {
                await SaveAsync(batch, summary);
                progress?.Report($"{Source}: {summary.NoticesRead} of {toCheck.Count} ads checked, {summary.EventsAdded} new from contractors");
            }
        }

        await SaveAsync(batch, summary);
        await _seen.RemoveOldAsync();
        return summary;
    }

    // Where to start the feed: 3 weeks back, or where the last run got to (an hour earlier, to be safe).
    private async Task<DateTimeOffset> StartAsync(DateTimeOffset now)
    {
        var windowStart = now - Window;
        var latest = _fromScratch ? null : await _seen.LatestFeedModifiedAtAsync();
        if (latest == null)
        {
            return windowStart;
        }

        var resume = new DateTimeOffset(latest.Value, TimeSpan.Zero).AddHours(-1);
        return resume > windowStart ? resume : windowStart;
    }

    // Checks one ad: fetch its entry, look up its employer, and keep it if the employer is a contractor.
    // If NAV or Brønnøysund fails for this ad, it isn't marked as checked: a run that reads this part of the
    // feed again (e.g. "collect nav --from-scratch") tries it again. The next normal run starts after the
    // newest checked ad, so a few failed ads can be missed; the summary counts them.
    private async Task CheckAsync(NavFeedItem item, Dictionary<string, Organisation> employers, Batch batch,
        CollectionSummary summary, CancellationToken cancellationToken)
    {
        try
        {
            var entry = await _nav.GetEntryAsync(item.Url!, cancellationToken);
            summary.NoticesRead++;

            var content = entry?.Content;
            var orgNumber = OrgNumber.Normalise(content?.Employer?.OrgNumber);
            if (content == null || orgNumber == null)
            {
                summary.CountSkipped(content == null ? "closed" : "no org number");
                batch.Seen.Add((item.Id!, item.DateModified.UtcDateTime));
                return;
            }

            var employer = await EmployerAsync(orgNumber, employers, batch);
            var jobAd = employer is { Found: true, IsContractor: true }
                ? NavAdMapper.ToEvent(item.Id!, content, employer, item.DateModified)
                : null;
            if (jobAd == null)
            {
                summary.CountSkipped("not a contractor");
            }
            else
            {
                batch.Events.Add(jobAd);
            }
            batch.Seen.Add((item.Id!, item.DateModified.UtcDateTime));
        }
        catch (Exception ex) when ((ex is HttpRequestException or TaskCanceledException) && !cancellationToken.IsCancellationRequested)
        {
            summary.CountSkipped("failed (NAV or Brønnøysund)");
        }
    }

    // What Brønnøysund says about an employer: from this run, from the database if it's fresh enough, or
    // looked up now (and saved with the next batch).
    private async Task<Organisation> EmployerAsync(string orgNumber, Dictionary<string, Organisation> employers, Batch batch)
    {
        if (employers.TryGetValue(orgNumber, out var known))
        {
            return known;
        }

        var now = _time.GetUtcNow().UtcDateTime;
        var saved = (await _organisations.GetManyAsync([orgNumber])).GetValueOrDefault(orgNumber);
        if (saved != null && now - saved.FetchedAt <= EmployerFactsFor)
        {
            employers[orgNumber] = saved;
            return saved;
        }

        var looked = await _brreg.GetAsync(orgNumber);
        looked.FetchedAt = now;
        employers[orgNumber] = looked;
        batch.Organisations.Add(looked);
        return looked;
    }

    // Saves a batch: the employers looked up, the contractors' job ads, and which ads were checked.
    private async Task SaveAsync(Batch batch, CollectionSummary summary)
    {
        await _organisations.SaveAsync(batch.Organisations);
        var (added, updated) = await _events.SaveAsync(batch.Events);
        summary.EventsAdded += added;
        summary.EventsUpdated += updated;
        await _seen.AddAsync(batch.Seen);
        batch.Clear();
    }

    // What's waiting to be saved.
    private class Batch
    {
        public List<TriggerEvent> Events { get; } = [];
        public List<Organisation> Organisations { get; } = [];
        public List<(string Uuid, DateTime FeedModifiedAt)> Seen { get; } = [];

        public int Count => Seen.Count;

        public void Clear()
        {
            Events.Clear();
            Organisations.Clear();
            Seen.Clear();
        }
    }
}
