using ProspectResearch.Core.Models;

namespace ProspectResearch.Core.Signals;

/// <summary>
/// Looks at a company and lists the signals that make it a better or worse prospect
/// for project-management software. All the rules and points live here, in one place,
/// so they're easy to change.
/// </summary>
public static class SignalDetector
{
    // Every fact we use so far comes from Brønnøysund's registers.
    private const string BrregSource = "Brønnøysundregistrene";

    /// <summary>
    /// Returns all signals found for one company. The list can be empty.
    /// </summary>
    public static List<Signal> Detect(Company company)
    {
        var signals = new List<Signal>();

        AddSizeSignal(company, signals);
        AddIndustrySignal(company, signals);
        AddContactSignals(company, signals);

        return signals;
    }

    // More employees usually means more projects and people to coordinate,
    // so a bigger need for project-management software.
    private static void AddSizeSignal(Company company, List<Signal> signals)
    {
        var employees = company.EmployeeCount;

        if (employees >= 50)
        {
            Add(signals, 3, $"Large company: {employees} employees");
        }
        else if (employees >= 20)
        {
            Add(signals, 2, $"Mid-sized company: {employees} employees");
        }
        else if (employees >= 10)
        {
            Add(signals, 1, $"Small company: {employees} employees");
        }
        // Under 10 (or not registered): no signal either way.
    }

    // The first two digits of the industry code say what kind of construction work it is.
    private static void AddIndustrySignal(Company company, List<Signal> signals)
    {
        var code = company.IndustryCode;

        if (code.StartsWith("41"))
        {
            Add(signals, 2, $"General contractor ({code}): runs whole building projects with subcontractors");
        }
        else if (code.StartsWith("42"))
        {
            Add(signals, 2, $"Civil engineering ({code}): large, long-running projects");
        }
        else if (code.StartsWith("43"))
        {
            Add(signals, 1, $"Specialised trade ({code}): smaller jobs, but still project-based");
        }
    }

    // Can a salesperson actually find and reach someone at this company?
    private static void AddContactSignals(Company company, List<Signal> signals)
    {
        if (company.CeoName != "")
        {
            Add(signals, 1, $"Named decision-maker: {company.CeoName} (daglig leder)");
        }
        else
        {
            Add(signals, -1, "No daglig leder registered: no named person to contact");
        }

        if (company.Website == "")
        {
            Add(signals, -1, "No website registered: harder to research, possibly less digital");
        }
    }

    // Small helper so each rule above stays one short line.
    private static void Add(List<Signal> signals, int points, string text)
    {
        signals.Add(new Signal { Text = text, Points = points, Source = BrregSource });
    }
}
