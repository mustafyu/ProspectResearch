using ProspectResearch.Core.Events;
using ProspectResearch.Core.Fit;
using ProspectResearch.Core.Relevance;

namespace ProspectResearch.Tests.Relevance;

/// <summary>
/// Tests for RelevanceEvaluator: the counting (precision, recall, rows that don't count), the changed-rows list,
/// the gate, and a regression guard on the real test set: today's code must never score below the newest run
/// saved in docs/test-runs (the standing rule in CLAUDE.md).
/// </summary>
public class RelevanceEvaluatorTests
{
    private static RelevanceItem Item(string id, string title, string cpv, RelevanceLabel scaffolding, string outcome = "shown") => new()
    {
        Id = $"Doffin:{id}", Type = EventType.OpenTender, Title = title, CpvCodes = cpv,
        Labels = Enum.GetValues<RentalCategory>().ToDictionary(r => r, r => r == RentalCategory.Scaffolding ? scaffolding : RelevanceLabel.Good),
        OutcomeWhenMade = Enum.GetValues<RentalCategory>().ToDictionary(r => r, _ => outcome),
    };

    private static TypeScore Scaffolding(RelevanceRun run) => run.Scores.Single(s => s.Rental == RentalCategory.Scaffolding);

    [Fact]
    public void PrecisionAndRecall_AreCountedFromTheLabels()
    {
        var items = new[]
        {
            Item("1", "Ny barnehage", "45214100", RelevanceLabel.Good),     // shown, good
            Item("2", "Ny vannledning", "45231300", RelevanceLabel.Good),   // hidden (civil works), good: missed
            Item("3", "Ny skole", "45214200", RelevanceLabel.Bad),          // shown, bad: wrongly shown
            Item("4", "Ny hall", "45212200", RelevanceLabel.Usikker),       // shown, usikker: right
        };

        var score = Scaffolding(RelevanceEvaluator.Evaluate(items, "test", new DateOnly(2026, 11, 9)));

        Assert.Equal((3, 1, 2, 1), (score.Shown, score.WronglyShown, score.Good, score.Missed));
        Assert.Equal(2.0 / 3, score.Precision, 3);
        Assert.Equal(0.5, score.Recall, 3);
    }

    [Fact]
    public void RowsHiddenByDistanceOrTheBigContractorSetting_DontCount()
    {
        var items = new[] { Item("1", "Ny skole", "45214200", RelevanceLabel.Bad, outcome: "hidden: OutsideArea (35 km)") };

        Assert.Equal(0, Scaffolding(RelevanceEvaluator.Evaluate(items, "test", new DateOnly(2026, 11, 9))).Shown);
    }

    [Fact]
    public void TheGate_FailsUnderTheTargets_AndWhenWorseThanBefore()
    {
        var good = new[] { Item("1", "Ny barnehage", "45214100", RelevanceLabel.Good) };
        var bad = new[] { Item("1", "Ny barnehage", "45214100", RelevanceLabel.Bad) };
        var passing = RelevanceEvaluator.Evaluate(good, "a", new DateOnly(2026, 11, 9));
        var failing = RelevanceEvaluator.Evaluate(bad, "b", new DateOnly(2026, 11, 9));

        // (The other types' labels are "good" everywhere, so only scaffolding is looked at here.)
        Assert.DoesNotContain(RelevanceEvaluator.GateFailures(passing, null), f => f.StartsWith("Scaffolding"));
        var failures = RelevanceEvaluator.GateFailures(failing, passing);
        Assert.Contains(failures, f => f.StartsWith("Scaffolding: precision") && f.Contains("under"));
        Assert.Contains(failures, f => f.StartsWith("Scaffolding: precision fell"));
    }

    [Fact]
    public void Changes_ListTheRowsWhoseDecisionChanged()
    {
        var before = RelevanceEvaluator.Evaluate([Item("1", "Ny vannledning", "45231300", RelevanceLabel.Good)], "a", new DateOnly(2026, 11, 9));
        var items = new[] { Item("1", "Ny vannledning", "45214100", RelevanceLabel.Good) }; // now a building code

        var change = Assert.Single(RelevanceEvaluator.Changes(before, RelevanceEvaluator.Evaluate(items, "b", new DateOnly(2026, 11, 9)), items),
            c => c.Rental == RentalCategory.Scaffolding);

        Assert.True(change.NowShown);
        Assert.True(change.IsBetter);
    }

    [Fact]
    public void TheRealTestSet_NeverScoresBelowTheNewestSavedRun()
    {
        var root = RepositoryRoot();
        var items = RelevanceSet.Load(Path.Combine(root, "tests", "ProspectResearch.Tests", "Relevance", "Fixtures", "relevance-set.json"));
        // The newest run of the whole set (half runs, Q7, measure fewer notices).
        var newest = Directory.GetFiles(Path.Combine(root, "docs", "test-runs"), "*.json").Order()
            .Last(f => RelevanceRun.Load(f).Half == null);
        var saved = RelevanceRun.Load(newest);
        // The AI's saved verdicts, if the newest run used them (Q5): no AI call here.
        var verdicts = saved.VerdictsFile != null ? RelevanceSet.LoadVerdicts(Path.Combine(root, saved.VerdictsFile)) : null;

        var now = RelevanceEvaluator.Evaluate(items, "test", DateOnly.FromDateTime(DateTime.Today), verdicts);

        foreach (var score in now.Scores)
        {
            var then = saved.Scores.Single(s => s.Rental == score.Rental);
            Assert.True(score.Precision >= then.Precision - 1e-9, $"{score.Rental}: precision {score.Precision:P0} < {then.Precision:P0} in {Path.GetFileName(newest)}");
            Assert.True(score.Recall >= then.Recall - 1e-9, $"{score.Rental}: recall {score.Recall:P0} < {then.Recall:P0} in {Path.GetFileName(newest)}");
        }
    }

    // The repository's root folder: the first parent of the test's folder with the solution file in it.
    private static string RepositoryRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !File.Exists(Path.Combine(dir.FullName, "ProspectResearch.slnx")))
        {
            dir = dir.Parent;
        }
        return dir?.FullName ?? throw new InvalidOperationException("Couldn't find the repository root (ProspectResearch.slnx).");
    }
}
