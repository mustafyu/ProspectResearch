using System.Text.Json.Serialization;

namespace ProspectResearch.Core.AI;

// These classes mirror the JSON that Claude sends back. Its shape is fixed by the JSON schema
// in ProspectRanker (structured output), so Claude's answer always fits these classes.

internal class AiRankingResponse
{
    // The companies in Claude's order, best first.
    [JsonPropertyName("prospects")]
    public List<AiRankedProspect> Prospects { get; set; } = new();
}

internal class AiRankedProspect
{
    [JsonPropertyName("orgNumber")]
    public string OrgNumber { get; set; } = "";

    [JsonPropertyName("goodFit")]
    public bool GoodFit { get; set; }

    // "high", "medium" or "low".
    [JsonPropertyName("confidence")]
    public string Confidence { get; set; } = "";

    [JsonPropertyName("reasons")]
    public List<AiReason> Reasons { get; set; } = new();
}

internal class AiReason
{
    [JsonPropertyName("text")]
    public string Text { get; set; } = "";

    // The signals this reason is based on, e.g. ["S1", "S3"].
    [JsonPropertyName("signalIds")]
    public List<string> SignalIds { get; set; } = new();
}
