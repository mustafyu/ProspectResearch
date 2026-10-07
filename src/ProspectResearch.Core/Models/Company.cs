namespace ProspectResearch.Core.Models;

/// <summary>
/// A company in our app. This is our own format, independent of where the data came from.
/// </summary>
public class Company
{
    // Norwegian organisation number (9 digits). Text, not a number, because it's an ID.
    public string OrgNumber { get; set; } = "";
    public string Name { get; set; } = "";
    public int EmployeeCount { get; set; }

    // Industry (NACE) code, e.g. "41.200". Construction starts with 41, 42 or 43.
    public string IndustryCode { get; set; } = "";

    // What the industry code means, e.g. "Oppføring av bygninger".
    public string IndustryDescription { get; set; } = "";
    public string Address { get; set; } = "";
    public string Municipality { get; set; } = "";

    // Company website. Empty if Brønnøysund has none registered.
    public string Website { get; set; } = "";

    // Name of the daglig leder (CEO). Empty if Brønnøysund has none registered.
    public string CeoName { get; set; } = "";

    // When the company was founded (stiftelsesdato). Null if Brønnøysund doesn't have it.
    // DateOnly is a date without a time of day, e.g. 2005-03-14.
    public DateOnly? FoundedDate { get; set; }
}
