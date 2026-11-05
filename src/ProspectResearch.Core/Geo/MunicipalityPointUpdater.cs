namespace ProspectResearch.Core.Geo;

/// <summary>
/// Fills the "MunicipalityPoints" table from Kartverket: asks for the list of municipalities and fetches the
/// point of each one that isn't saved yet. The first run is about 357 requests (under a minute); after that
/// only new municipality numbers (rare: after a municipality reform). The API's CollectorWorker runs it with
/// the other steps; the console's "collect" too.
/// </summary>
public class MunicipalityPointUpdater
{
    private readonly KartverketClient _kartverket;
    private readonly MunicipalityPointStore _store;
    private readonly TimeSpan _pauseBetweenRequests;

    /// <summary>Creates an updater. The pause is for tests (none); by default 0.1 second, to be polite.</summary>
    public MunicipalityPointUpdater(KartverketClient kartverket, MunicipalityPointStore store, TimeSpan? pauseBetweenRequests = null)
    {
        _kartverket = kartverket;
        _store = store;
        _pauseBetweenRequests = pauseBetweenRequests ?? TimeSpan.FromSeconds(0.1);
    }

    /// <summary>Fetches the missing points. Returns how many were added. Errors from Kartverket are passed on.</summary>
    public async Task<int> UpdateAsync(IProgress<string>? progress = null, CancellationToken cancellationToken = default)
    {
        var saved = await _store.GetAllAsync();
        var municipalities = await _kartverket.ListMunicipalitiesAsync(cancellationToken);
        var missing = municipalities.Where(m => !saved.ContainsKey(m.Number)).ToList();

        var added = new List<MunicipalityPoint>();
        foreach (var municipality in missing)
        {
            if (await _kartverket.GetMunicipalityPointAsync(municipality.Number, cancellationToken) is { } point)
            {
                added.Add(new MunicipalityPoint { Number = municipality.Number, Name = municipality.Name, Latitude = point.Latitude, Longitude = point.Longitude });
            }
            await Task.Delay(_pauseBetweenRequests, cancellationToken);
        }

        await _store.SaveAsync(added);
        progress?.Report($"Kartverket: {added.Count} municipality points added ({saved.Count + added.Count} in all)");
        return added.Count;
    }
}
