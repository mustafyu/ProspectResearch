using ProspectResearch.Core.Organisations;

namespace ProspectResearch.Core.Leads;

/// <summary>
/// The timing groups the list is sorted by (PRODUCT_DIRECTION.md "Sort by timing"), first group first:
/// open tenders (contractors price site setup now), contracts won (they plan the site before the start),
/// approved projects (later, from Matrikkelen), then the weak relationship openers (job ads, new company,
/// new daglig leder).
/// </summary>
public enum LeadCategory
{
    OpenTender = 0,
    ContractWon = 1,
    ApprovedProject = 2,
    Opener = 3,
}

/// <summary>
/// One row in the results list: a project (an open tender, no contractor yet) or a contractor with
/// everything that recently happened to it. Built by LeadSearch.
/// </summary>
public record Lead
{
    /// <summary>The timing group the lead is sorted in (its strongest event decides).</summary>
    public required LeadCategory Category { get; init; }

    /// <summary>A project's title, or the contractor's name.</summary>
    public required string Name { get; init; }

    /// <summary>The contractor's org number; null for a project (an open tender).</summary>
    public string? OrgNumber { get; init; }

    /// <summary>What Brønnøysund says about the contractor (null for a project, or if not looked up yet).</summary>
    public Organisation? Contractor { get; init; }

    /// <summary>What recently happened, most important first (the first one is the row's "Hva skjedde").</summary>
    public required IReadOnlyList<LeadEvent> Events { get; init; }

    /// <summary>
    /// For a contract won by several companies on one notice (LeadSearch.SharedNoticeWinners or more; usually
    /// a framework agreement): the row is the notice, named by its title, and these are the winners' names
    /// (Brønnøysund's when known). Empty for every other row. (E7e)
    /// </summary>
    public IReadOnlyList<string> Winners { get; init; } = [];

    /// <summary>The risk flag (never changes the order).</summary>
    public required RiskFlag Risk { get; init; }

    /// <summary>The event the row shows: the first one.</summary>
    public LeadEvent Main => Events[0];
}
