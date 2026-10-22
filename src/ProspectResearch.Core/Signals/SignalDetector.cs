using ProspectResearch.Core.Models;

namespace ProspectResearch.Core.Signals;

/// <summary>
/// Looks at a company and lists the signals that make it a better or worse prospect
/// for project-management software. All the rules and points live here, in one place,
/// so they're easy to change.
/// </summary>
public static class SignalDetector
{
    /// <summary>
    /// Returns all signals found for one company. The list can be empty.
    /// </summary>
    public static List<Signal> Detect(Company company)
    {
        var signals = new List<Signal>();

        AddSizeSignal(company, signals);
        AddIndustrySignal(company, signals);
        AddContactSignals(company, signals);
        AddAgeSignal(company, signals);
        AddAccountsSignals(company, signals);

        return signals;
    }

    /// <summary>
    /// The signals we can find before looking up contact info: size, industry, age and (if they're filled in)
    /// the accounts. Used to pick which companies are worth the slow contact lookups (see ProspectSelector).
    /// The contact rules are left out on purpose: before the lookup, every company would just lose points
    /// for "no contact person", which says nothing about the company.
    /// </summary>
    public static List<Signal> DetectWithoutContactInfo(Company company)
    {
        var signals = new List<Signal>();

        AddSizeSignal(company, signals);
        AddIndustrySignal(company, signals);
        AddAgeSignal(company, signals);
        AddAccountsSignals(company, signals);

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
        if (company.ContactName != "")
        {
            Add(signals, 1, $"Named contact: {company.ContactName} ({company.ContactRole})");
        }
        else
        {
            Add(signals, -1, "No contact person registered: no named person to contact");
        }

        if (company.Website == "")
        {
            Add(signals, -1, "No website found: harder to research, possibly less digital");
        }

        if (company.Email != "")
        {
            Add(signals, 1, $"Company email found: {company.Email}", company.EmailSource);
        }
    }

    // Established companies tend to have a steady pipeline of projects to manage.
    // Very new ones may not have many projects yet.
    private static void AddAgeSignal(Company company, List<Signal> signals)
    {
        if (company.FoundedDate == null)
        {
            return; // No founding date registered: no signal either way.
        }

        // ".Value" takes the actual date out of the nullable "DateOnly?".
        var founded = company.FoundedDate.Value;
        var years = YearsSince(founded);

        if (years >= 10)
        {
            Add(signals, 1, $"Established company: founded {founded.Year} ({years} years ago)");
        }
        else if (years < 2)
        {
            Add(signals, -1, $"Very new company: founded {founded:yyyy-MM-dd}, may not have a steady project pipeline yet");
        }
        // 2 to 9 years: no signal either way.
    }

    // Revenue shows the real size of the business, growth shows momentum (growing companies
    // often need better tools to keep up), and a loss can mean they're cutting costs.
    private static void AddAccountsSignals(Company company, List<Signal> signals)
    {
        if (company.Revenue == null)
        {
            return; // No accounts: no signal either way.
        }

        var revenue = company.Revenue.Value;
        var year = company.AccountsYear;
        var source = DataSources.BrregAccounts;

        if (revenue >= 100_000_000)
        {
            Add(signals, 2, $"High revenue: {MoneyText.Format(revenue)} in {year}", source);
        }
        else if (revenue >= 20_000_000)
        {
            Add(signals, 1, $"Solid revenue: {MoneyText.Format(revenue)} in {year}", source);
        }

        var growth = company.RevenueGrowthPercent;
        if (growth >= 20)
        {
            Add(signals, 2, $"Fast-growing: revenue up {growth:0}% from {year - 1} to {year}", source);
        }
        else if (growth >= 5)
        {
            Add(signals, 1, $"Growing: revenue up {growth:0}% from {year - 1} to {year}", source);
        }
        else if (growth <= -15)
        {
            // "{-growth:0}" turns -22 into "22", since the text already says "down".
            Add(signals, -1, $"Shrinking: revenue down {-growth:0}% from {year - 1} to {year}", source);
        }

        if (company.Profit < 0)
        {
            Add(signals, -1, $"Loss-making: lost {MoneyText.Format(-company.Profit.Value)} in {year}, may be cutting costs", source);
        }
    }

    // Whole years between a date and today, like calculating someone's age.
    private static int YearsSince(DateOnly date)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        var years = today.Year - date.Year;

        // If this year's "anniversary" hasn't happened yet, it's one year less.
        if (date.AddYears(years) > today)
        {
            years--;
        }

        return years;
    }

    // Small helper so each rule above stays one short line.
    // "source = DataSources.Brreg" is an optional parameter: if a rule doesn't pass a source,
    // Brønnøysund is used, since that's where most of our facts come from.
    private static void Add(List<Signal> signals, int points, string text, string source = DataSources.Brreg)
    {
        signals.Add(new Signal { Text = text, Points = points, Source = source });
    }
}
