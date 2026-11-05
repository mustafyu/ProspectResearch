namespace ProspectResearch.Core.Organisations;

/// <summary>
/// The current daglig leder of a contractor we follow: one row in the "KnownLeaders" table. LeaderWatcher
/// compares it with Brønnøysund when the company's roles change, and saves a "Ny leder" event if the name
/// is different. Least data: only the current leader's name and since when; no earlier leaders, no birth
/// dates (public register data, see PRODUCT_DIRECTION.md "Wording and legal rules").
/// </summary>
public class KnownLeader
{
    /// <summary>The company's org number (the key).</summary>
    public string OrgNumber { get; set; } = "";

    /// <summary>The daglig leder's name as Brønnøysund writes it, or null if the company has none.</summary>
    public string? Name { get; set; }

    /// <summary>When Brønnøysund last changed the daglig leder role (its "sistEndret"), if it says.</summary>
    public DateOnly? Since { get; set; }

    /// <summary>When we last read it from Brønnøysund (UTC).</summary>
    public DateTime CheckedAt { get; set; }
}
