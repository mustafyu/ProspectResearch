using ProspectResearch.Core.Fit;

namespace ProspectResearch.Core.Relevance;

/// <summary>
/// Whether a firm renting one kind of equipment should see a tender or contract (the quality review, Q5;
/// docs/RELEVANCE_GUIDE.md): show it, show it tagged "usikker", or hide it. The order matters: a customer
/// renting several kinds gets the best answer of them (Yes beats Unsure beats No).
/// </summary>
public enum Verdict
{
    /// <summary>Hide it: the work doesn't use this equipment.</summary>
    No,

    /// <summary>Can't tell from the text: show it, tagged "usikker".</summary>
    Unsure,

    /// <summary>Show it: the work probably uses this equipment.</summary>
    Yes,
}

/// <summary>
/// The AI's verdict on one notice (Q5): one Verdict per rental type, the words from the notice it's based on,
/// and whether the notice is a tender to hire equipment. Comes from a saved TenderCheck of this very text.
/// </summary>
/// <param name="PerType">The verdict per rental type (a type that's missing counts as Unsure).</param>
/// <param name="Quote">Words copied from the notice's title or description (always found there), or null.</param>
/// <param name="IsEquipmentHire">True if the AI says the notice is about hiring equipment (tag "Leie av utstyr").</param>
public record AiVerdicts(IReadOnlyDictionary<RentalCategory, Verdict> PerType, string? Quote, bool IsEquipmentHire)
{
    /// <summary>The verdict for one rental type (Unsure if the AI didn't give one).</summary>
    public Verdict For(RentalCategory rental) => PerType.TryGetValue(rental, out var verdict) ? verdict : Verdict.Unsure;
}
