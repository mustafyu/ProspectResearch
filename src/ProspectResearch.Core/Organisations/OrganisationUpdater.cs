using ProspectResearch.Core.Brreg;
using ProspectResearch.Core.Events;

namespace ProspectResearch.Core.Organisations;

/// <summary>
/// Keeps the "Organisations" table up to date: looks up in Brønnøysund every award winner, and every buyer
/// of an event without a county, that isn't saved yet or was last looked up more than a week ago (a number
/// Brønnøysund didn't know: after a month). The API's CollectorWorker runs it after the collectors; the
/// console's "collect" command too. The first run looks up about 2,000 organisations (10–15 minutes);
/// later runs only the new ones and the week-old ones.
/// </summary>
public class OrganisationUpdater
{
    /// <summary>How old a lookup may get before it's done again.</summary>
    public static readonly TimeSpan RefreshAfter = TimeSpan.FromDays(7);

    /// <summary>How long to wait before asking again about a number Brønnøysund didn't know.</summary>
    public static readonly TimeSpan RetryNotFoundAfter = TimeSpan.FromDays(30);

    // Save every this many lookups, so a stopped run keeps what it found.
    private const int SaveEvery = 50;

    private readonly BrregOrganisationClient _brreg;
    private readonly OrganisationStore _organisations;
    private readonly EventStore _events;
    private readonly TimeProvider _time;
    private readonly TimeSpan _pauseBetweenLookups;

    /// <summary>
    /// Creates an updater. The last two parameters are for tests: a pretend clock and no pause.
    /// </summary>
    /// <param name="pauseBetweenLookups">A short pause between organisations, to be polite to Brønnøysund.
    /// Default: 0.1 second.</param>
    public OrganisationUpdater(BrregOrganisationClient brreg, OrganisationStore organisations, EventStore events,
        TimeProvider? time = null, TimeSpan? pauseBetweenLookups = null)
    {
        _brreg = brreg;
        _organisations = organisations;
        _events = events;
        _time = time ?? TimeProvider.System;
        _pauseBetweenLookups = pauseBetweenLookups ?? TimeSpan.FromSeconds(0.1);
    }

    /// <summary>
    /// Looks up everything that's missing or out of date, and saves it. Reports a line every 100 lookups.
    /// One organisation that fails (HttpRequestException) is counted and skipped; it's tried again next run.
    /// </summary>
    public async Task<OrganisationUpdateSummary> UpdateAsync(IProgress<string>? progress = null, CancellationToken cancellationToken = default)
    {
        var due = await DueAsync();
        var summary = new OrganisationUpdateSummary { Due = due.Count };
        var batch = new List<Organisation>();

        foreach (var orgNumber in due)
        {
            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                var organisation = await _brreg.GetAsync(orgNumber);
                organisation.FetchedAt = _time.GetUtcNow().UtcDateTime;
                batch.Add(organisation);
                if (organisation.Found) summary.Found++; else summary.NotFound++;
            }
            catch (Exception ex) when ((ex is HttpRequestException or TaskCanceledException) && !cancellationToken.IsCancellationRequested)
            {
                summary.Failed++; // Brønnøysund down or too slow: try this one again next run
            }

            if (batch.Count >= SaveEvery)
            {
                await _organisations.SaveAsync(batch);
                batch.Clear();
            }

            var done = summary.Found + summary.NotFound + summary.Failed;
            if (done % 100 == 0)
            {
                progress?.Report($"Brønnøysund: {done} of {due.Count} organisations looked up");
            }

            await Task.Delay(_pauseBetweenLookups, cancellationToken);
        }

        await _organisations.SaveAsync(batch);
        return summary;
    }

    // The org numbers to look up now: in the events, and not saved or saved too long ago. Sorted, so a
    // run's order is predictable.
    private async Task<List<string>> DueAsync()
    {
        var now = _time.GetUtcNow().UtcDateTime;
        var saved = await _organisations.ListFetchedAtAsync();
        var wanted = await _events.ListOrgNumbersToLookUpAsync();

        return wanted
            .Where(orgNumber => !saved.TryGetValue(orgNumber, out var last)
                                || now - last.FetchedAt > (last.Found ? RefreshAfter : RetryNotFoundAfter))
            .ToList();
    }
}

/// <summary>What one OrganisationUpdater run did, for the console and the API's log.</summary>
public class OrganisationUpdateSummary
{
    /// <summary>How many organisations were due (new, or last looked up too long ago).</summary>
    public int Due { get; init; }

    public int Found { get; set; }

    /// <summary>Brønnøysund has no unit with this number (a typo in the notice, or a deleted company).</summary>
    public int NotFound { get; set; }

    /// <summary>Couldn't be looked up this time (Brønnøysund down); tried again next run.</summary>
    public int Failed { get; set; }

    public override string ToString()
    {
        return $"Brønnøysund: {Due} organisations due, {Found} found, {NotFound} not found, {Failed} failed";
    }
}
