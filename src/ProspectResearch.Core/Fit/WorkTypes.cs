using ProspectResearch.Core.Relevance;

namespace ProspectResearch.Core.Fit;

/// <summary>
/// Which work needs what a rental firm rents, in two tables:
/// - for tenders and contracts, the kind of work (Relevance/WorkKind, from TenderRules; E7b);
/// - for the companies in job ads, new companies and new leaders (and contracts whose kind is unclear), the
///   contractor's industry code.
/// Industry codes: for each RentalCategory, the industry codes (SN2025,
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

    // The kinds of work that use each category (E7b). FIRST GUESSES (2026-11-06), to check against real lists.
    // WorkKind.Services (operation, cleaning, snow clearing) uses none; WorkKind.Unclear always passes.
    private static readonly Dictionary<RentalCategory, WorkKind[]> Kinds = new()
    {
        // Any physical site with a crew.
        [RentalCategory.Toilets] = [WorkKind.Building, WorkKind.Renovation, WorkKind.CivilWorks, WorkKind.Demolition, WorkKind.ElectricalLighting, WorkKind.Telecom],
        [RentalCategory.SiteHuts] = [WorkKind.Building, WorkKind.Renovation, WorkKind.CivilWorks, WorkKind.Demolition, WorkKind.ElectricalLighting, WorkKind.Telecom],
        // Working at height: buildings, interiors, street lights.
        [RentalCategory.Lifts] = [WorkKind.Building, WorkKind.Renovation, WorkKind.ElectricalLighting],
        // Facades, roofs, taking buildings down.
        [RentalCategory.Scaffolding] = [WorkKind.Building, WorkKind.Renovation, WorkKind.Demolition],
        // Drying buildings.
        [RentalCategory.Dehumidifiers] = [WorkKind.Building, WorkKind.Renovation],
        // Outdoor sites in the dark season: civil works, and building sites and demolition, which are outdoor
        // sites through a winter (Q5, docs/RELEVANCE_GUIDE.md; start dates are rarely known, so all year).
        [RentalCategory.LightingTowers] = [WorkKind.CivilWorks, WorkKind.Building, WorkKind.Demolition],
    };

    // The kinds the guide leaves open for a category until the rental firms are asked (docs/RELEVANCE_GUIDE.md):
    // shown, tagged "usikker".
    private static readonly Dictionary<RentalCategory, WorkKind[]> UnsureKinds = new()
    {
        [RentalCategory.SiteHuts] = [WorkKind.RoadOperation],
        [RentalCategory.Toilets] = [WorkKind.RoadOperation],
        [RentalCategory.LightingTowers] = [WorkKind.RoadOperation],
    };

    /// <summary>
    /// Whether this kind of work uses at least one of the categories the customer rents. Always true for
    /// WorkKind.Unclear: what the rules can't tell is shown (the AI check, E7c, can decide later).
    /// </summary>
    public static bool UsesAny(WorkKind kind, IEnumerable<RentalCategory> rents)
    {
        return kind == WorkKind.Unclear || rents.Any(category => VerdictFor(kind, category) != Verdict.No);
    }

    /// <summary>
    /// The rules' verdict for one kind of work and one category (Q5): Yes if the category uses it, Unsure for
    /// the guide's open cases (road operation contracts), No otherwise. (WorkKind.Unclear: Unsure.)
    /// </summary>
    public static Verdict VerdictFor(WorkKind kind, RentalCategory category)
    {
        if (kind == WorkKind.Unclear || UnsureKinds.GetValueOrDefault(category, []).Contains(kind))
        {
            return Verdict.Unsure;
        }
        return Kinds[category].Contains(kind) ? Verdict.Yes : Verdict.No;
    }

    /// <summary>The industry code prefixes of the contractors that use one category.</summary>
    public static IReadOnlyList<string> PrefixesFor(RentalCategory category)
    {
        return CodePrefixes[category];
    }

    // A stricter list for the openers (job ads, new companies, new leaders; E7e): without a contract, only the
    // company's trade says whether it will need the equipment. Decided with the user 2026-11-08 after reading
    // the Oslo list: for scaffolding and lifts only building construction, roofing, facades, painting and
    // masonry (SN2025: 43.41 roofing, 43.42 other building construction work, 43.91 masonry, 43.99 other
    // specialised work, 43.34 painting and glazing). Tiles, plumbing, heat pumps and electricians are left out.
    // The other categories use their usual list.
    private static readonly Dictionary<RentalCategory, string[]> OpenerCodePrefixes = new()
    {
        [RentalCategory.Scaffolding] = ["41", "43.34", "43.41", "43.42", "43.91", "43.99"],
        [RentalCategory.Lifts] = ["41", "43.34", "43.41", "43.42", "43.91", "43.99"],
    };

    /// <summary>
    /// Whether a contractor with this industry code uses at least one of the categories the customer rents.
    /// False for an unknown code. "forOpener" = for a job ad, a new company or a new leader: the stricter list.
    /// </summary>
    public static bool UsesAny(string? industryCode, IEnumerable<RentalCategory> rents, bool forOpener = false)
    {
        return industryCode != null && rents.Any(category => PrefixesFor(category, forOpener).Any(industryCode.StartsWith));
    }

    // The list to use for one category: the openers' stricter one where there is one.
    private static string[] PrefixesFor(RentalCategory category, bool forOpener)
    {
        return forOpener && OpenerCodePrefixes.TryGetValue(category, out var strict) ? strict : CodePrefixes[category];
    }
}
