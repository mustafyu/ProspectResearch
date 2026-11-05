namespace ProspectResearch.Core.Events;

/// <summary>
/// What happened (see PRODUCT_DIRECTION.md, "Event types"). The list is sorted by these, in this order:
/// open tenders first (by deadline), then contracts won, approved projects, and the weaker job ads / new leaders.
/// Saved in the database as text ("OpenTender"), so adding a new type later doesn't change old rows.
/// </summary>
public enum EventType
{
    /// <summary>An open tender (anbud) from Doffin or TED: contractors are pricing the job now.</summary>
    OpenTender,

    /// <summary>A contract was awarded (tildeling): the winning contractor will soon set up the site.</summary>
    ContractWon,

    /// <summary>A building permit (rammetillatelse / igangsettingstillatelse), contractor often not known.</summary>
    ApprovedProject,

    /// <summary>A contractor advertised a job (NAV).</summary>
    JobAd,

    /// <summary>A contractor got a new daglig leder (Brønnøysund, see Organisations/LeaderWatcher).</summary>
    NewLeader,

    /// <summary>A new contractor company was registered (Brønnøysund, see Collector/NewCompanyCollector).</summary>
    NewCompany,
}
