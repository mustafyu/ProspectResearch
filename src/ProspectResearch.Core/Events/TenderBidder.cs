namespace ProspectResearch.Core.Events;

/// <summary>
/// One company that bid for a contract, from an award notice: one row in the "TenderBidders" table.
/// Only TED's award files list every bidder (Doffin only names the winners). Saved now so a later
/// milestone can show "likely bidders" on an open tender (contractors that bid on similar work nearby)
/// without fetching all the award files again. EventStore.SaveBiddersAsync writes them.
/// </summary>
public class TenderBidder
{
    // The database's own row number.
    public long Id { get; set; }

    /// <summary>Which source, e.g. DataSources.Ted.</summary>
    public string Source { get; set; } = "";

    /// <summary>The award notice's ID at the source, e.g. TED "725241-2026" (the same as its event's SourceId).</summary>
    public string SourceId { get; set; } = "";

    /// <summary>The bidder's org number, cleaned up (9 digits), or null if the notice has none.</summary>
    public string? OrgNumber { get; set; }

    public string? Name { get; set; }

    /// <summary>True if this bidder got a contract (it's then also a ContractWon event).</summary>
    public bool Won { get; set; }
}
