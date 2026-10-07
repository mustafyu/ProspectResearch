using ProspectResearch.Core.Models;

namespace ProspectResearch.Core.AI;

/// <summary>
/// The outcome of one AI ranking call: the prospects in the AI's order (with reasons filled in),
/// plus how many tokens it used and roughly what it cost, so every run's cost is visible.
/// </summary>
public class AiRankingResult
{
    // Best first, according to the AI.
    public List<Prospect> RankedProspects { get; set; } = new();

    // Which Claude model did the ranking, e.g. "claude-haiku-4-5".
    public string Model { get; set; } = "";

    // Tokens are the units Claude is billed in (roughly ¾ of a word each).
    public long InputTokens { get; set; }
    public long OutputTokens { get; set; }

    // Estimated cost of this call in US dollars, calculated from the token counts and the model's price.
    public decimal EstimatedCostUsd { get; set; }
}

/// <summary>
/// Thrown when the AI ranking couldn't be done (bad API key, no internet, an unusable answer, ...).
/// Its Message is written for the user. The search catches it and falls back to the signal ranking.
/// </summary>
public class AiRankingFailedException : Exception
{
    public AiRankingFailedException(string message, Exception? innerException = null)
        : base(message, innerException)
    {
    }
}
