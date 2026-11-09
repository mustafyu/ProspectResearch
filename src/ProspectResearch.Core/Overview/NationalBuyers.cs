namespace ProspectResearch.Core.Overview;

/// <summary>
/// Buyers that build all over Norway (E7e, named by the user 2026-11-08): their notices often give only the
/// county of their head office as the place, which says nothing about where the work is. When such a notice
/// names no other place, EventOverview shows "sted ikke kjent" (WorkPlaceBasis.BuyersHeadOffice) instead of
/// a distance to the head office.
/// </summary>
public static class NationalBuyers
{
    // How their names start in TED and Doffin, in capitals ("Statens vegvesen", "AVINOR AS", "Helse Sør-Øst RHF").
    private static readonly string[] NamePrefixes =
    [
        "AVINOR", "FORSVARSBYGG", "STATSBYGG", "HELSE SØR-ØST", "BANE NOR", "STATENS VEGVESEN", "NYE VEIER",
    ];

    /// <summary>True if the buyer's name is one of the national buyers.</summary>
    public static bool IsNational(string? buyerName)
    {
        var name = (buyerName ?? "").Trim().ToUpperInvariant();
        return name != "" && NamePrefixes.Any(name.StartsWith);
    }
}
