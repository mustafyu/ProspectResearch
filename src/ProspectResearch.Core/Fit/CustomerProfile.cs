using ProspectResearch.Core.Geo;

namespace ProspectResearch.Core.Fit;

/// <summary>
/// One of the rental firm's depots: where it delivers from. The address is found with Kartverket
/// (KartverketClient.FindAddressAsync) when the firm sets it up.
/// </summary>
/// <param name="Name">How the user knows it, e.g. the address "Storgata 1, 6413 MOLDE".</param>
/// <param name="MunicipalityNumber">The depot's municipality, e.g. "1506".</param>
/// <param name="Point">Where it is on the map.</param>
public record Depot(string Name, string MunicipalityNumber, GeoPoint Point)
{
    /// <summary>The depot's county (the municipality number's first 2 digits).</summary>
    public string? CountyNumber => Regions.Counties.OfMunicipality(MunicipalityNumber);
}

/// <summary>
/// One rental firm's setup, which decides what fits them (see FitFilter): what they rent, where they deliver
/// from and how far, and whether they want to see the big contractors (PRODUCT_DIRECTION.md "Customer setup").
/// Set once in the settings later (U1).
/// </summary>
public record CustomerProfile
{
    /// <summary>The radius choices the website offers, in km (null = the whole county of each depot).</summary>
    public static readonly IReadOnlyList<int> RadiusChoicesKm = [15, 30, 50];

    /// <summary>The largest radius accepted (a straight line across most of a county).</summary>
    public const int MaxRadiusKm = 300;

    /// <summary>What the firm rents out. At least one.</summary>
    public required IReadOnlySet<RentalCategory> Rents { get; init; }

    /// <summary>Where the firm delivers from. At least one.</summary>
    public required IReadOnlyList<Depot> Depots { get; init; }

    /// <summary>How far from a depot it delivers, in km (straight line); null = the whole county of each depot.</summary>
    public int? RadiusKm { get; init; }

    /// <summary>Show the big contractors too (off by default: they have framework deals with the big chains).</summary>
    public bool IncludeBigContractors { get; init; }

    /// <summary>
    /// Show job ads, new companies and new leaders too ("Vis også stillingsannonser og nye firma"). Off by
    /// default (decided 2026-11-09): tenders and contracts won are the leads; the others are weak signals.
    /// </summary>
    public bool IncludeOpeners { get; init; }

    /// <summary>The counties the depots are in.</summary>
    public IReadOnlySet<string> DepotCounties => Depots.Select(d => d.CountyNumber).OfType<string>().ToHashSet();

    /// <summary>
    /// What's wrong with the setup, as codes the website can translate: "noRentals" (nothing to rent),
    /// "noDepots" (nowhere to deliver from), "depotOutsideCounties" (a depot not in one of today's counties),
    /// "badRadius" (not between 1 and MaxRadiusKm km). Empty if it's fine.
    /// </summary>
    public List<string> Validate()
    {
        var problems = new List<string>();
        if (Rents.Count == 0)
        {
            problems.Add("noRentals");
        }
        if (Depots.Count == 0)
        {
            problems.Add("noDepots");
        }
        if (Depots.Any(depot => depot.CountyNumber == null))
        {
            problems.Add("depotOutsideCounties");
        }
        if (RadiusKm is < 1 or > MaxRadiusKm)
        {
            problems.Add("badRadius");
        }
        return problems;
    }
}
