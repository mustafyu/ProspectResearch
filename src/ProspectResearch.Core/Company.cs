namespace ProspectResearch.Core;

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
    public string Address { get; set; } = "";
    public string Municipality { get; set; } = "";
}
