using ProspectResearch.Core.Fit;

namespace ProspectResearch.Core.Relevance;

/// <summary>One notice for the AI to read: a short ID for this call, and the text (all public tender text).</summary>
public record TenderToCheck(string Id, string Title, string? Description, string? CpvCodes);

/// <summary>
/// The AI's answer for one notice: the kind of work (null = it couldn't tell), the words it's based on, and
/// (version 3, Q5) a verdict per rental type and whether it's a tender to hire equipment.
/// </summary>
public record TenderAnswer(string Id, WorkKind? Kind, string? Quote,
    IReadOnlyDictionary<RentalCategory, Verdict>? Verdicts = null, bool IsEquipmentHire = false);

/// <summary>
/// What one call gave back: the answers, the model, the tokens and the cost (always filled in, because the
/// tokens are paid for even when the answer can't be used), and a problem if the answer couldn't be used
/// (cut off, declined, unreadable).
/// </summary>
public record ClassifierResult(
    IReadOnlyList<TenderAnswer> Answers, string Model, long InputTokens, long OutputTokens, decimal CostNok, string? Problem = null);

/// <summary>
/// Reads notices and says what kind of work they are (E7c). ClaudeTenderClassifier asks Claude; the tests use
/// a fake, so they never call the AI. TenderChecker decides which notices to send and checks the answers.
/// </summary>
public interface ITenderClassifier
{
    /// <summary>The most one call with these notices can cost, in NOK (checked against the monthly limit first).</summary>
    decimal MaxCostNok(IReadOnlyList<TenderToCheck> tenders);

    /// <summary>
    /// Reads the notices (one call). Throws TenderCheckFailedException if the AI can't be reached or refuses the
    /// key; then nothing was paid for.
    /// </summary>
    Task<ClassifierResult> ClassifyAsync(IReadOnlyList<TenderToCheck> tenders, CancellationToken cancellationToken = default);
}

/// <summary>
/// The AI check couldn't run (no connection, the key was refused, Claude is down). An InvalidOperationException,
/// so the API's collector logs it as an expected problem and tries again at the next run.
/// </summary>
public class TenderCheckFailedException(string message, Exception? inner = null) : InvalidOperationException(message, inner);
