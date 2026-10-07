namespace ProspectResearch.Core.Models;

/// <summary>
/// One reason why a company is (or isn't) a good prospect, written by the AI,
/// together with the signals that prove it. A reason without evidence is never kept.
/// </summary>
public class Reason
{
    // E.g. "Revenue grew 23% to NOK 10.1 bn, so they're taking on more projects."
    public string Text { get; set; } = "";

    // The signals (our facts, with their sources) that this reason is based on.
    public List<Signal> Evidence { get; set; } = new();
}
