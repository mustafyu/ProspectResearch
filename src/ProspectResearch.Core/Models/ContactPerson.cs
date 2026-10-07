namespace ProspectResearch.Core.Models;

/// <summary>
/// A person registered in a role at a company, e.g. Kari Nordmann, "Daglig leder".
/// </summary>
public class ContactPerson
{
    public string Name { get; set; } = "";

    // The role as Brønnøysund describes it, e.g. "Daglig leder" or "Styrets leder".
    public string Role { get; set; } = "";

    // When Brønnøysund's record of this role was last changed.
    public DateOnly? LastChanged { get; set; }
}
