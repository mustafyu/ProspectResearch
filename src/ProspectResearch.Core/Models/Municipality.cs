namespace ProspectResearch.Core.Models;

/// <summary>
/// A Norwegian municipality (kommune), e.g. number "4601", name "BERGEN".
/// Brønnøysund filters companies by the number, but people search by the name.
/// </summary>
public class Municipality
{
    // 4-digit municipality number. Text, not a number, because it can start with 0 (e.g. "0301" for Oslo).
    public string Number { get; set; } = "";

    // Brønnøysund writes names in capital letters, e.g. "BERGEN".
    public string Name { get; set; } = "";
}
