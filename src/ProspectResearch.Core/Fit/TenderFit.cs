using ProspectResearch.Core.Relevance;

namespace ProspectResearch.Core.Fit;

/// <summary>
/// Decides whether a tender or contract is worth showing to a firm renting one kind of equipment (the quality
/// review, Q5; docs/RELEVANCE_GUIDE.md). Used by FitFilter. In order, the first that applies decides:
/// 1. a tender to hire equipment (WorkKind.EquipmentHire): Yes for the category being hired, No for the rest
///    (hired site huts: toilets Unsure, since a hut rig often has toilet units);
/// 2. a hard rule (TenderClass.IsHardRule: obvious junk, road operation contracts, lift installation): the
///    rules' table (WorkTypes.VerdictFor);
/// 3. the AI's verdict, when it has checked this very text (TenderClass.Ai);
/// 4. the rules' table for the kind of work; an Unclear kind without an AI verdict: null (nobody can tell; the
///    fit filter shows it, and for a contract the winner's industry decides).
/// </summary>
public static class TenderFit
{
    /// <summary>
    /// The verdict for a customer renting several categories: the best of them (Yes, then Unsure). Null when
    /// nobody can tell for any of them and none says Yes or Unsure.
    /// </summary>
    public static Verdict? Judge(TenderClass work, IEnumerable<RentalCategory> rents)
    {
        var verdicts = rents.Select(rental => Judge(work, rental)).ToList();
        if (verdicts.Contains(Verdict.Yes))
        {
            return Verdict.Yes;
        }
        if (verdicts.Contains(Verdict.Unsure))
        {
            return Verdict.Unsure;
        }
        return verdicts.Contains(null) ? null : Verdict.No;
    }

    /// <summary>The verdict for one category, or null when nobody can tell (see the class comment).</summary>
    public static Verdict? Judge(TenderClass work, RentalCategory rental)
    {
        if (work.Kind == WorkKind.EquipmentHire)
        {
            return work.HiredCategory == rental ? Verdict.Yes
                : work.HiredCategory == RentalCategory.SiteHuts && rental == RentalCategory.Toilets ? Verdict.Unsure
                : Verdict.No;
        }
        if (work.IsHardRule)
        {
            return WorkTypes.VerdictFor(work.Kind, rental);
        }
        if (work.Ai is { } ai)
        {
            return ai.For(rental);
        }
        return work.Kind == WorkKind.Unclear ? null : WorkTypes.VerdictFor(work.Kind, rental);
    }

    /// <summary>True when the AI's verdict decided it (not a hard rule, not equipment hire), for the page's "why".</summary>
    public static bool DecidedByAi(TenderClass work) =>
        work.Ai != null && !work.IsHardRule && work.Kind != WorkKind.EquipmentHire;
}
