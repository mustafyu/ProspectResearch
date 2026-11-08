using ProspectResearch.Core.AI;
using ProspectResearch.Core.Relevance;

namespace ProspectResearch.Tests.Relevance;

/// <summary>
/// A pretend AI for the tender check tests: it answers with whatever the test sets up, by the notice's title,
/// and remembers what it was asked. No internet, no cost.
/// </summary>
internal class FakeTenderClassifier : ITenderClassifier
{
    /// <summary>The answer per notice title: the kind and the quote (both may be null).</summary>
    public Dictionary<string, (WorkKind? Kind, string? Quote)> AnswersByTitle { get; } = new();

    /// <summary>The batches it was asked about, in order.</summary>
    public List<IReadOnlyList<TenderToCheck>> Calls { get; } = [];

    /// <summary>What MaxCostNok says about any batch.</summary>
    public decimal MaxCostPerCall { get; set; } = 0.05m;

    /// <summary>Set to make every answer unusable (like a cut-off answer).</summary>
    public string? Problem { get; set; }

    public decimal MaxCostNok(IReadOnlyList<TenderToCheck> tenders) => MaxCostPerCall;

    public Task<ClassifierResult> ClassifyAsync(IReadOnlyList<TenderToCheck> tenders, CancellationToken cancellationToken = default)
    {
        Calls.Add(tenders);
        var answers = tenders
            .Where(t => AnswersByTitle.ContainsKey(t.Title))
            .Select(t => new TenderAnswer(t.Id, AnswersByTitle[t.Title].Kind, AnswersByTitle[t.Title].Quote))
            .ToList();
        // 1,000 input and 100 output tokens per call: NOK 0.0018 at the default rate.
        var cost = AiPrices.HaikuCostNok(1000, 100, AiPrices.DefaultUsdToNok);
        return Task.FromResult(new ClassifierResult(Problem == null ? answers : [], AiPrices.HaikuModel, 1000, 100, cost, Problem));
    }
}
