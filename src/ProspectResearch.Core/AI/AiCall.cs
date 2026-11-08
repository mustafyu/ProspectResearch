namespace ProspectResearch.Core.AI;

/// <summary>
/// One call to Claude: one row in the "AiCalls" table. Every call is logged with its tokens and its cost in
/// NOK, so AiSpending can stop at the monthly limit (E7c: NOK 100, a hard stop) and anyone can see what the
/// AI has cost. Never holds the prompt or the answer.
/// </summary>
public class AiCall
{
    /// <summary>The row's own number (the database picks it).</summary>
    public long Id { get; set; }

    /// <summary>When the call was made (UTC).</summary>
    public DateTime At { get; set; }

    /// <summary>What it was for, e.g. "tenderCheck".</summary>
    public string Purpose { get; set; } = "";

    /// <summary>Which model answered, e.g. "claude-haiku-5-5".</summary>
    public string Model { get; set; } = "";

    public long InputTokens { get; set; }
    public long OutputTokens { get; set; }

    /// <summary>The cost worked out from the tokens (AiPrices), in NOK.</summary>
    public decimal CostNok { get; set; }
}
