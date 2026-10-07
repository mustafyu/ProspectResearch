namespace ProspectResearch.Core.Models;

/// <summary>
/// A company we're evaluating as a sales prospect: the company itself,
/// the signals we found about it, and the score those signals add up to.
/// </summary>
public class Prospect
{
    public Company Company { get; set; } = new();

    public List<Signal> Signals { get; set; } = new();

    // The score is calculated from the signals every time you ask for it,
    // so it can never get out of sync with them. Higher = better prospect.
    public int Score => Signals.Sum(s => s.Points);
}
