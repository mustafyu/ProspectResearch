using ProspectResearch.Core.Fit;
using ProspectResearch.Core.Relevance;

namespace ProspectResearch.Tests.Fit;

/// <summary>
/// Tests for TenderFit (Q5): equipment hire only for the hired category, a hard rule beats the AI, the AI's
/// verdict beats the kind-of-work table, an unclear kind without the AI is "nobody can tell" (null), and a
/// customer renting several categories gets the best answer.
/// </summary>
public class TenderFitTests
{
    private static TenderClass Work(WorkKind kind, bool hard = false, AiVerdicts? ai = null, RentalCategory? hired = null) =>
        new(kind, WorkKindBasis.Cpv, "45000000", false) { IsHardRule = hard, Ai = ai, HiredCategory = hired };

    private static AiVerdicts Ai(params (RentalCategory Rental, Verdict Verdict)[] verdicts) =>
        new(verdicts.ToDictionary(v => v.Rental, v => v.Verdict), "et sitat", false);

    [Fact]
    public void EquipmentHire_IsYesForTheHiredCategory_AndNoForTheRest()
    {
        var scaffolding = Work(WorkKind.EquipmentHire, hard: true, hired: RentalCategory.Scaffolding);
        var huts = Work(WorkKind.EquipmentHire, hard: true, hired: RentalCategory.SiteHuts);

        Assert.Equal(Verdict.Yes, TenderFit.Judge(scaffolding, RentalCategory.Scaffolding));
        Assert.Equal(Verdict.No, TenderFit.Judge(scaffolding, RentalCategory.Lifts));
        Assert.Equal(Verdict.Unsure, TenderFit.Judge(huts, RentalCategory.Toilets)); // a hut rig often has toilets
    }

    [Fact]
    public void AHardRule_WinsOverTheAi()
    {
        var subsidy = Work(WorkKind.SubsidyCompetition, hard: true, ai: Ai((RentalCategory.SiteHuts, Verdict.Yes)));
        var road = Work(WorkKind.RoadOperation, hard: true);

        Assert.Equal(Verdict.No, TenderFit.Judge(subsidy, RentalCategory.SiteHuts));
        Assert.Equal(Verdict.Unsure, TenderFit.Judge(road, RentalCategory.SiteHuts)); // the guide leaves it open
        Assert.Equal(Verdict.No, TenderFit.Judge(road, RentalCategory.Scaffolding));
    }

    [Fact]
    public void TheAi_WinsOverTheKindOfWork()
    {
        // A bridge: civil works by the codes (no scaffolding), but the AI says scaffolding is used.
        var bridge = Work(WorkKind.CivilWorks, ai: Ai((RentalCategory.Scaffolding, Verdict.Yes), (RentalCategory.Lifts, Verdict.Unsure)));

        Assert.Equal(Verdict.Yes, TenderFit.Judge(bridge, RentalCategory.Scaffolding));
        Assert.Equal(Verdict.Unsure, TenderFit.Judge(bridge, RentalCategory.Lifts));
        Assert.Equal(Verdict.Unsure, TenderFit.Judge(bridge, RentalCategory.Toilets)); // no verdict given: unsure
        Assert.True(TenderFit.DecidedByAi(bridge));
    }

    [Fact]
    public void WithoutTheAi_TheKindOfWorkDecides_AndUnclearIsNobodyCanTell()
    {
        Assert.Equal(Verdict.Yes, TenderFit.Judge(Work(WorkKind.Building), RentalCategory.LightingTowers)); // outdoor site in winter
        Assert.Equal(Verdict.No, TenderFit.Judge(Work(WorkKind.CivilWorks), RentalCategory.Dehumidifiers));
        Assert.Null(TenderFit.Judge(Work(WorkKind.Unclear), RentalCategory.Lifts));
    }

    [Fact]
    public void SeveralCategories_GetTheBestAnswer()
    {
        var work = Work(WorkKind.Renovation, ai: Ai((RentalCategory.Lifts, Verdict.No), (RentalCategory.Scaffolding, Verdict.Unsure)));

        Assert.Equal(Verdict.Unsure, TenderFit.Judge(work, [RentalCategory.Lifts, RentalCategory.Scaffolding]));
        Assert.Equal(Verdict.No, TenderFit.Judge(work, [RentalCategory.Lifts]));
        Assert.Null(TenderFit.Judge(Work(WorkKind.Unclear), [RentalCategory.Lifts, RentalCategory.Toilets]));
    }
}
