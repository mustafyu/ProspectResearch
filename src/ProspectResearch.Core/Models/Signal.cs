namespace ProspectResearch.Core.Models;

/// <summary>
/// One concrete fact that makes a company a better (or worse) prospect,
/// together with where the fact came from. Example:
///   Text = "Large company: 85 employees", Points = 3, Source = "Brønnøysundregistrene"
/// Later, Claude uses these as evidence, so every signal must be a checkable fact.
/// </summary>
public class Signal
{
    // What we found, written so a salesperson understands it.
    public string Text { get; set; } = "";

    // How much it counts. Positive = better prospect, negative = worse.
    public int Points { get; set; }

    // Where the fact comes from, so anyone can check it.
    public string Source { get; set; } = "";
}
