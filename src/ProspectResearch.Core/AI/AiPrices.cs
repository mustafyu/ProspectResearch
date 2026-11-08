namespace ProspectResearch.Core.AI;

/// <summary>
/// What Claude costs, to log each call's price and stop at the monthly limit. Prices from Anthropic's model
/// list (checked 2026-11-06): Claude Haiku 5.5 costs $0.10 per million input tokens and $0.50 per million
/// output tokens (for prompts up to 100K tokens; ours are far smaller). The NOK rate is set on the high side
/// on purpose ("Ai:UsdToNok", 12 by default): the cost is never underestimated, so the limit holds.
/// </summary>
public static class AiPrices
{
    /// <summary>The model the tender check uses.</summary>
    public const string HaikuModel = "claude-haiku-5-5";

    private const decimal HaikuInputUsdPerMillion = 0.10m;
    private const decimal HaikuOutputUsdPerMillion = 0.50m;

    /// <summary>The default NOK per USD, a little above the real rate (about 11.7 when the news test ran).</summary>
    public const decimal DefaultUsdToNok = 12m;

    /// <summary>What a Haiku call with these tokens costs, in NOK.</summary>
    public static decimal HaikuCostNok(long inputTokens, long outputTokens, decimal usdToNok)
    {
        var usd = (inputTokens * HaikuInputUsdPerMillion + outputTokens * HaikuOutputUsdPerMillion) / 1_000_000m;
        return usd * usdToNok;
    }
}
