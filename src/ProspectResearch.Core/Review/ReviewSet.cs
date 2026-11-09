using ProspectResearch.Core.Events;
using ProspectResearch.Core.Fit;
using ProspectResearch.Core.Geo;
using ProspectResearch.Core.Leads;
using ProspectResearch.Core.Models;
using ProspectResearch.Core.Overview;
using ProspectResearch.Core.Relevance;

namespace ProspectResearch.Core.Review;

/// <summary>One place to review: a name, its depot (found with Kartverket) and the delivery radius.</summary>
public record ReviewPlace(string Name, Depot Depot, int RadiusKm);

/// <summary>
/// One notice in the quality review (docs/RELEVANCE_GUIDE.md): a tender or a contract won, with what the
/// labeller needs (title, buyer, winners, CPV codes, description, place) and what the search does with it
/// today for each of the six rental types (Outcomes: "shown", or "hidden: " and why). The labels are filled
/// in by hand, outside the program.
/// </summary>
public record ReviewRow
{
    /// <summary>"Doffin:2026-117171": the source and its notice ID.</summary>
    public required string Id { get; init; }

    /// <summary>"TED" when the same notice is also on TED (merged in the search), else "".</summary>
    public string AlsoOn { get; init; } = "";

    public required EventType Type { get; init; }
    public required string Title { get; init; }
    public required string Buyer { get; init; }

    /// <summary>The winners of a contract won ("" for a tender).</summary>
    public string Winners { get; init; } = "";

    public decimal? ValueNok { get; init; }

    /// <summary>The bid deadline (tenders) or the publication day (contracts won).</summary>
    public DateOnly? Date { get; init; }

    /// <summary>Where the work is, as the search knows it: a municipality, or else the county.</summary>
    public string Place { get; init; } = "";

    /// <summary>Straight-line km from the nearest review depot; null if only the county is known.</summary>
    public double? DistanceKm { get; init; }

    /// <summary>Which review places it came from: "Oslo; Drammen", or "Nasjonalt utvalg".</summary>
    public required string ReviewPlaces { get; init; }

    public string? CpvCodes { get; init; }
    public string? Description { get; init; }

    /// <summary>What the rules (and the AI check) say today: "renovation (CPV 45453000)".</summary>
    public string Work { get; init; } = "";

    public bool IsFrameworkAgreement { get; init; }
    public required string Url { get; init; }

    /// <summary>For each rental type: "shown", or "hidden: " + the reason.</summary>
    public required IReadOnlyDictionary<RentalCategory, string> Outcomes { get; init; }
}

/// <summary>
/// Builds the quality review's rows (step 2 of the quality plan, 2026-11-09): every recent tender and contract
/// won near each review place (shown, or hidden for its content), the ones just outside the radius (within
/// EdgeKm more, to catch wrong places), and a random national sample from the other counties. One row per
/// notice: an award with several winners is one row, and a TED notice that the search merges with a Doffin
/// notice is folded into it. Uses the same EventOverview and FitFilter as the search, so the outcomes are
/// exactly what a customer would see today. The console's "export-review" writes the rows to a file.
/// </summary>
public class ReviewSet
{
    /// <summary>How far outside the radius rows are still taken (to check the place guesses).</summary>
    public const double EdgeKm = 10;

    // How far back to read: open tenders can be published months before their deadline (like LeadSearch).
    private const int ReadBackDays = 180;

    private readonly EventOverview _overview;
    private readonly MunicipalityPointStore _points;

    public ReviewSet(EventOverview overview, MunicipalityPointStore points)
    {
        _overview = overview;
        _points = points;
    }

    /// <summary>
    /// The review rows for these places, plus "nationalSample" random notices from the counties none of the
    /// places is in ("seed" makes the sample the same each time).
    /// </summary>
    public async Task<List<ReviewRow>> BuildAsync(IReadOnlyList<ReviewPlace> places, int nationalSample, int seed, DateOnly today)
    {
        var rows = (await _overview.ListAsync(today.AddDays(-ReadBackDays)))
            .Where(r => r.Event.Type is EventType.OpenTender or EventType.ContractWon && LeadSearch.IsRecent(r.Event, today))
            .ToList();
        var foldedIntoDoffin = TedCopiesOfDoffinNotices(rows);

        // Notice ID → the review places it was found for, and its outcomes (per place, the first one wins).
        var found = new Dictionary<string, (List<string> Places, Dictionary<RentalCategory, string> Outcomes, double? Km)>();
        foreach (var place in places)
        {
            foreach (var row in rows)
            {
                var outcomes = Outcomes(row, [place.Depot], place.RadiusKm, out var km, out var inReview);
                if (!inReview)
                {
                    continue;
                }
                var id = IdOf(row.Event);
                if (!found.TryGetValue(id, out var entry))
                {
                    entry = ([], outcomes, km);
                    found[id] = entry;
                }
                if (!entry.Places.Contains(place.Name))
                {
                    entry.Places.Add(place.Name);
                }
            }
        }

        // The national sample: notices in counties none of the places is in, judged within their own county.
        var placeCounties = places.Select(p => p.Depot.CountyNumber).OfType<string>().ToHashSet();
        var points = await _points.GetAllAsync();
        var others = rows
            .Where(r => r.CountyNumber != null && !placeCounties.Contains(r.CountyNumber) && !found.ContainsKey(IdOf(r.Event)))
            .GroupBy(r => IdOf(r.Event))
            .Select(g => g.First())
            .Where(r => !foldedIntoDoffin.ContainsKey(IdOf(r.Event)))
            .OrderBy(r => IdOf(r.Event))
            .ToList();
        var random = new Random(seed);
        foreach (var row in others.OrderBy(_ => random.Next()).Take(nationalSample))
        {
            var depot = CountyDepot(row.CountyNumber!, points);
            if (depot == null)
            {
                continue;
            }
            var outcomes = Outcomes(row, [depot], radiusKm: null, out _, out _);
            found[IdOf(row.Event)] = (["Nasjonalt utvalg"], outcomes, null);
        }

        // One row per notice, with all its winners; TED copies folded into their Doffin notice.
        var result = new List<ReviewRow>();
        foreach (var notice in rows.GroupBy(r => IdOf(r.Event)))
        {
            if (!found.TryGetValue(notice.Key, out var entry) || foldedIntoDoffin.ContainsKey(notice.Key))
            {
                continue;
            }
            var first = notice.First();
            var e = first.Event;
            var work = first.Work ?? TenderRules.Classify(e);
            result.Add(new ReviewRow
            {
                Id = notice.Key,
                AlsoOn = foldedIntoDoffin.ContainsValue(notice.Key) ? DataSources.Ted : "",
                Type = e.Type,
                Title = e.Title,
                Buyer = e.BuyerName,
                Winners = string.Join(", ", notice
                    .Select(r => r.Contractor is { Found: true, Name: { } name } ? name : r.Event.ContractorName)
                    .Where(n => !string.IsNullOrWhiteSpace(n))
                    .Distinct()),
                ValueNok = e.ValueNok,
                Date = e.Type == EventType.OpenTender ? e.Deadline : e.PublishedOn,
                Place = first.WorkPlaceName ?? Regions.Counties.NameOf(first.CountyNumber) ?? "",
                DistanceKm = entry.Km is { } km ? Math.Round(km, 1) : null,
                ReviewPlaces = string.Join("; ", entry.Places),
                CpvCodes = e.CpvCodes,
                Description = e.Description,
                Work = work == null ? "" : $"{work.Kind} ({work.Basis}: {work.BasisValue})",
                IsFrameworkAgreement = work?.IsFrameworkAgreement == true,
                Url = e.SourceUrl,
                Outcomes = entry.Outcomes,
            });
        }

        return result
            .OrderBy(r => r.ReviewPlaces == "Nasjonalt utvalg" ? 1 : 0)
            .ThenBy(r => r.ReviewPlaces)
            .ThenBy(r => r.Type)
            .ThenBy(r => r.Title)
            .ToList();
    }

    /// <summary>"Doffin:2026-117171": a notice's ID in the review (the source and its own ID).</summary>
    public static string IdOf(TriggerEvent e) => $"{e.Source}:{e.SourceId}";

    // The outcome for each rental type, for a customer with these depots and this radius (null = the whole
    // county). "inReview" is false for rows far outside the area (or with no known place).
    private static Dictionary<RentalCategory, string> Outcomes(EventRow row, IReadOnlyList<Depot> depots, int? radiusKm,
        out double? km, out bool inReview)
    {
        var outcomes = new Dictionary<RentalCategory, string>();
        km = null;
        inReview = false;
        foreach (var rental in Enum.GetValues<RentalCategory>())
        {
            var profile = new CustomerProfile { Rents = new HashSet<RentalCategory> { rental }, Depots = depots, RadiusKm = radiusKm };
            var fit = FitFilter.Check(row, profile);
            km = fit.DistanceKm;
            var nearEdge = fit.Reason == FitReason.OutsideArea && radiusKm is { } r && fit.DistanceKm is { } d && d <= r + EdgeKm;
            inReview |= fit.Reason is not (FitReason.OutsideArea or FitReason.PlaceUnknown) || nearEdge;
            outcomes[rental] = fit.Fits ? "shown" : $"hidden: {fit.Reason}" + (nearEdge ? $" ({fit.DistanceKm:0} km)" : "");
        }
        return outcomes;
    }

    // TED notices the search merges into a Doffin notice (EventMerger), as TED ID → Doffin ID: they're the
    // same procurement, labelled once.
    private static Dictionary<string, string> TedCopiesOfDoffinNotices(List<EventRow> rows)
    {
        var byUrl = rows.GroupBy(r => r.Event.SourceUrl).ToDictionary(g => g.Key, g => IdOf(g.First().Event));
        var copies = new Dictionary<string, string>();
        foreach (var merged in EventMerger.Merge(rows).Where(e => e.Sources.Count == 2))
        {
            if (merged.Sources[0].Source == DataSources.Doffin && merged.Sources[1].Source == DataSources.Ted
                && byUrl.TryGetValue(merged.Sources[1].Url, out var ted) && byUrl.TryGetValue(merged.Sources[0].Url, out var doffin))
            {
                copies.TryAdd(ted, doffin);
            }
        }
        return copies;
    }

    // A depot somewhere in the county, for judging a national sample notice within its own county.
    private static Depot? CountyDepot(string county, IReadOnlyDictionary<string, MunicipalityPoint> points)
    {
        var point = points.Values.Where(p => Regions.Counties.OfMunicipality(p.Number) == county).OrderBy(p => p.Number).FirstOrDefault();
        return point == null ? null : new Depot(point.Name, point.Number, point.Point);
    }
}
