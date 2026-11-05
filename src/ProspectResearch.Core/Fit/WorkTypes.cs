namespace ProspectResearch.Core.Fit;

/// <summary>
/// Which contractors need what a rental firm rents: for each RentalCategory, the industry codes (SN2025,
/// as Brønnøysund gives them, e.g. "43.340") of the contractors that use it. A code matches when it starts
/// with one of the prefixes ("43.3" matches "43.320", "43.330" and "43.340").
/// These are FIRST GUESSES (2026-11-05), like the old signal points were: check them with a rental firm
/// before launch (see CLAUDE.md "In parallel"). Contractors outside groups 41–43 never match: related
/// trades (construction staffing 78.2, landscaping 81.3, concrete products 23.6) are left out for now.
/// </summary>
public static class WorkTypes
{
    // SN2025 groups used below:
    //   41      buildings (oppføring av bygninger)
    //   42      civil engineering: roads, rail, bridges, utilities
    //   43.1    demolition and site preparation (riving, grunnarbeid)
    //   43.2    installation: electrical, plumbing, ventilation
    //   43.3    finishing: plastering, joinery, floors and walls, painting and glazing
    //   43.4    specialised building work: roofing and other
    //   43.5    specialised civil engineering
    //   43.9    other specialised work: masonry, other
    private static readonly Dictionary<RentalCategory, string[]> CodePrefixes = new()
    {
        // Every site with a crew needs toilets.
        [RentalCategory.Toilets] = ["41", "42", "43"],
        // Site setup on building and civil sites, and groundworks.
        [RentalCategory.SiteHuts] = ["41", "42", "43.1", "43.5"],
        // Working at height: builders, installers, finishers, roofers.
        [RentalCategory.Lifts] = ["41", "43.2", "43.3", "43.4", "43.9"],
        // Facades, roofs, masonry, painting.
        [RentalCategory.Scaffolding] = ["41", "43.3", "43.4", "43.9"],
        // Drying new buildings and water damage: builders, plumbers, floor layers, painters.
        [RentalCategory.Dehumidifiers] = ["41", "43.2", "43.3"],
        // Outdoor sites in the dark season: roads, rail, groundworks.
        [RentalCategory.LightingTowers] = ["42", "43.1", "43.5"],
    };

    /// <summary>The industry code prefixes of the contractors that use one category.</summary>
    public static IReadOnlyList<string> PrefixesFor(RentalCategory category)
    {
        return CodePrefixes[category];
    }

    /// <summary>
    /// Whether a contractor with this industry code uses at least one of the categories the customer rents.
    /// False for an unknown code.
    /// </summary>
    public static bool UsesAny(string? industryCode, IEnumerable<RentalCategory> rents)
    {
        return industryCode != null && rents.Any(category => CodePrefixes[category].Any(industryCode.StartsWith));
    }
}
