namespace ProspectResearch.Core.Models;

/// <summary>
/// A company we're evaluating as a sales prospect: the company itself,
/// the signals we found about it, and the score those signals add up to.
/// If the AI ranking step ran, it also has the AI's reasons, confidence and fit.
/// </summary>
public class Prospect
{
    public Company Company { get; set; } = new();

    public List<Signal> Signals { get; set; } = new();

    // The score is calculated from the signals every time you ask for it,
    // so it can never get out of sync with them. Higher = better prospect.
    public int Score => Signals.Sum(s => s.Points);

    // ---- Filled in by the AI ranking step (empty if it didn't run) ----

    // Up to 3 reasons, each backed by signals.
    public List<Reason> Reasons { get; set; } = new();

    // How sure the AI is about this assessment: "high", "medium" or "low". Empty if no AI ranking.
    public string Confidence { get; set; } = "";

    // False if the AI thinks the company clearly doesn't match what's being sold. Null if no AI ranking.
    public bool? GoodFit { get; set; }
}
