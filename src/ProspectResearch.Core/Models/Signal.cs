namespace ProspectResearch.Core.Models;

/// <summary>
/// One concrete fact that makes a company a better (or worse) prospect, with everything needed to
/// show it, sort by it and check it. Example:
///   Kind = Timing, Code = "growth.fast", Values = { percent: "25", fromYear: "2024", toYear: "2025" },
///   Text = "Fast-growing: revenue up 25% from 2024 to 2025", Points = 2,
///   Source = "Regnskapsregisteret (Brønnøysundregistrene)", Date = 2025-12-31, Url = (Brønnøysund page),
///   Reliability = Registry
/// The website builds its own text (in Norwegian or English) from Code + Values; Text is the same fact
/// in English for Claude, the Excel/CSV files and the console. Claude uses these as evidence, so every
/// signal must be a checkable fact. The rules that make them are in Signals/SignalDetector.cs.
/// </summary>
public class Signal
{
    // What we found, as an English sentence a salesperson understands.
    public string Text { get; set; } = "";

    // How much it counts. Positive = better prospect, negative = worse.
    public int Points { get; set; }

    // Where the fact comes from, so anyone can check it (see DataSources).
    public string Source { get; set; } = "";

    // What the fact says about the company: fit, timing, reach or risk.
    public SignalKind Kind { get; set; }

    // Which rule found it, e.g. "size.large" or "growth.fast". Stable: the website translates by it.
    public string Code { get; set; } = "";

    // The numbers and names in the fact, e.g. { "employees": "85" }, so the website can write its own text.
    public Dictionary<string, string> Values { get; set; } = new();

    // When the fact is from, e.g. the end of the accounts year or when a role last changed. Null if it has no date.
    public DateOnly? Date { get; set; }

    // A page where the fact can be checked, e.g. the company's page at Brønnøysund. Null if there's none.
    public string? Url { get; set; }

    // How much the fact can be trusted.
    public Reliability Reliability { get; set; }
}
