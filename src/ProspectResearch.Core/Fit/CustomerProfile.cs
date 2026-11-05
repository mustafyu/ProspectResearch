using ProspectResearch.Core.Regions;

namespace ProspectResearch.Core.Fit;

/// <summary>
/// One rental firm's setup, which decides what fits them (see FitFilter): what they rent, where they deliver,
/// and whether they want to see the big contractors. Set once in the settings later (U1, PRODUCT_DIRECTION.md
/// "Customer setup").
/// Where they deliver is a list of counties for now. The setup in PRODUCT_DIRECTION.md is depot address(es)
/// plus a radius (15/30/50 km or the whole county); that needs distances (Kartverket), which come in E6.
/// </summary>
public record CustomerProfile
{
    /// <summary>What the firm rents out. At least one.</summary>
    public required IReadOnlySet<RentalCategory> Rents { get; init; }

    /// <summary>The counties the firm delivers to (2-digit numbers, e.g. "15"). At least one.</summary>
    public required IReadOnlySet<string> Counties { get; init; }

    /// <summary>Show the big contractors too (off by default: they have framework deals with the big chains).</summary>
    public bool IncludeBigContractors { get; init; }

    /// <summary>
    /// What's wrong with the setup, as codes the website can translate: "noRentals" (nothing to rent),
    /// "noCounties" (nowhere to deliver), "unknownCounty" (a number that isn't one of today's counties).
    /// Empty if it's fine.
    /// </summary>
    public List<string> Validate()
    {
        var problems = new List<string>();
        if (Rents.Count == 0)
        {
            problems.Add("noRentals");
        }
        if (Counties.Count == 0)
        {
            problems.Add("noCounties");
        }
        if (Counties.Any(county => Regions.Counties.NameOf(county) == null))
        {
            problems.Add("unknownCounty");
        }
        return problems;
    }
}
