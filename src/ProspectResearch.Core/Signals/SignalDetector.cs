using System.Globalization;
using ProspectResearch.Core.Brreg;
using ProspectResearch.Core.Models;

namespace ProspectResearch.Core.Signals;

/// <summary>
/// Looks at a company and lists the facts ("signals") that make it a better or worse prospect
/// for project-management software. All the rules and points live here, in one place,
/// so they're easy to change. Every fact gets a kind (fit, timing, reach, risk), a code + values
/// the website can translate, a date, a link to check it, and how reliable it is (see Signal).
/// </summary>
public static class SignalDetector
{
    // A role that hasn't changed for this many years may no longer be true (the person may have left).
    private const int OutdatedAfterYears = 5;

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
        var values = Values(("employees", employees));

        if (employees >= 50)
        {
            signals.Add(Fact(SignalKind.Fit, "size.large", 3, $"Large company: {employees} employees", values, url: CompanyPage(company)));
        }
        else if (employees >= 20)
        {
            signals.Add(Fact(SignalKind.Fit, "size.mid", 2, $"Mid-sized company: {employees} employees", values, url: CompanyPage(company)));
        }
        else if (employees >= 10)
        {
            signals.Add(Fact(SignalKind.Fit, "size.small", 1, $"Small company: {employees} employees", values, url: CompanyPage(company)));
        }
        // Under 10 (or not registered): no signal either way.
    }

    // The first two digits of the industry code say what kind of construction work it is.
    private static void AddIndustrySignal(Company company, List<Signal> signals)
    {
        var code = company.IndustryCode;
        var values = Values(("code", code), ("description", company.IndustryDescription));

        if (code.StartsWith("41"))
        {
            signals.Add(Fact(SignalKind.Fit, "industry.building", 2,
                $"General contractor ({code}): runs whole building projects with subcontractors", values, url: CompanyPage(company)));
        }
        else if (code.StartsWith("42"))
        {
            signals.Add(Fact(SignalKind.Fit, "industry.civil", 2,
                $"Civil engineering ({code}): large, long-running projects", values, url: CompanyPage(company)));
        }
        else if (code.StartsWith("43"))
        {
            signals.Add(Fact(SignalKind.Fit, "industry.trades", 1,
                $"Specialised trade ({code}): smaller jobs, but still project-based", values, url: CompanyPage(company)));
        }
    }

    // Can a salesperson actually find and reach someone at this company? And has the leader changed lately?
    private static void AddContactSignals(Company company, List<Signal> signals)
    {
        if (company.ContactName != "")
        {
            // A role that hasn't changed in years may be out of date: say so, so the salesperson double-checks.
            var updated = company.ContactRoleUpdated;
            var reliability = updated != null && YearsSince(updated.Value) >= OutdatedAfterYears
                ? Reliability.Outdated
                : Reliability.Registry;

            signals.Add(Fact(SignalKind.Reach, "contact.named", 1,
                $"Named contact: {company.ContactName} ({company.ContactRole})",
                Values(("name", company.ContactName), ("role", company.ContactRole)),
                date: updated, url: CompanyPage(company), reliability: reliability));

            // The role changed within the last year: possibly a new leader, who is often open to new ways of working.
            if (updated != null && updated.Value > Today().AddYears(-1))
            {
                signals.Add(Fact(SignalKind.Timing, "contact.recentlyChanged", 1,
                    $"Possibly a new {company.ContactRole}: the role was changed {updated.Value:yyyy-MM-dd}",
                    Values(("role", company.ContactRole), ("date", updated.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture))),
                    date: updated, url: CompanyPage(company)));
            }
        }
        else
        {
            signals.Add(Fact(SignalKind.Reach, "contact.missing", -1,
                "No contact person registered: no named person to contact", url: CompanyPage(company)));
        }

        if (company.Website == "")
        {
            signals.Add(Fact(SignalKind.Reach, "website.missing", -1,
                "No website found: harder to research, possibly less digital", url: CompanyPage(company)));
        }

        if (company.Email != "")
        {
            // Found on the company's own website, so it's confirmed by the company itself.
            signals.Add(Fact(SignalKind.Reach, "email.found", 1, $"Company email found: {company.Email}",
                Values(("email", company.Email)),
                source: company.EmailSource, url: WebsiteLink(company.Website), reliability: Reliability.Confirmed));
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
            signals.Add(Fact(SignalKind.Fit, "age.established", 1,
                $"Established company: founded {founded.Year} ({years} years ago)",
                Values(("year", founded.Year), ("years", years)), date: founded, url: CompanyPage(company)));
        }
        else if (years < 2)
        {
            signals.Add(Fact(SignalKind.Risk, "age.veryNew", -1,
                $"Very new company: founded {founded:yyyy-MM-dd}, may not have a steady project pipeline yet",
                Values(("date", founded.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture))), date: founded, url: CompanyPage(company)));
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
        // The accounts cover the whole year, so the fact is dated at the year's end.
        DateOnly? yearEnd = year != null ? new DateOnly(year.Value, 12, 31) : null;
        var url = CompanyPage(company);

        if (revenue >= 100_000_000)
        {
            signals.Add(Fact(SignalKind.Fit, "revenue.high", 2, $"High revenue: {MoneyText.Format(revenue)} in {year}",
                Values(("amount", revenue), ("year", year)), source, yearEnd, url));
        }
        else if (revenue >= 20_000_000)
        {
            signals.Add(Fact(SignalKind.Fit, "revenue.solid", 1, $"Solid revenue: {MoneyText.Format(revenue)} in {year}",
                Values(("amount", revenue), ("year", year)), source, yearEnd, url));
        }

        var growth = company.RevenueGrowthPercent;
        // Whole percent, without a minus: "down 22%" already says it's negative. AwayFromZero rounds .5 up,
        // like the "{growth:0}" in the texts below, so the values and the text always agree.
        var growthValues = growth == null
            ? null
            : Values(("percent", Math.Round(Math.Abs(growth.Value), MidpointRounding.AwayFromZero)), ("fromYear", year - 1), ("toYear", year));
        if (growth >= 20)
        {
            signals.Add(Fact(SignalKind.Timing, "growth.fast", 2, $"Fast-growing: revenue up {growth:0}% from {year - 1} to {year}",
                growthValues, source, yearEnd, url));
        }
        else if (growth >= 5)
        {
            signals.Add(Fact(SignalKind.Timing, "growth.growing", 1, $"Growing: revenue up {growth:0}% from {year - 1} to {year}",
                growthValues, source, yearEnd, url));
        }
        else if (growth <= -15)
        {
            // "{-growth:0}" turns -22 into "22", since the text already says "down".
            signals.Add(Fact(SignalKind.Risk, "growth.shrinking", -1, $"Shrinking: revenue down {-growth:0}% from {year - 1} to {year}",
                growthValues, source, yearEnd, url));
        }

        if (company.Profit < 0)
        {
            var loss = -company.Profit.Value;
            signals.Add(Fact(SignalKind.Risk, "profit.loss", -1, $"Loss-making: lost {MoneyText.Format(loss)} in {year}, may be cutting costs",
                Values(("amount", loss), ("year", year)), source, yearEnd, url));
        }
    }

    // ---- Helpers ----

    // One fact. The "= ..." parameters are optional: most facts come from Brønnøysund, have no date,
    // and are as reliable as the register.
    private static Signal Fact(
        SignalKind kind,
        string code,
        int points,
        string text,
        Dictionary<string, string>? values = null,
        string source = DataSources.Brreg,
        DateOnly? date = null,
        string? url = null,
        Reliability reliability = Reliability.Registry)
    {
        return new Signal
        {
            Kind = kind,
            Code = code,
            Points = points,
            Text = text,
            Values = values ?? new(),
            Source = source,
            Date = date,
            Url = url,
            Reliability = reliability,
        };
    }

    // Makes the Values of a fact: each value as plain text, written the same way on every computer
    // ("1500000", "25", "2025"), so the website can format it in the user's language.
    // "params" lets the caller list any number of (name, value) pairs.
    private static Dictionary<string, string> Values(params (string Key, object? Value)[] pairs)
    {
        return pairs
            .Where(pair => pair.Value != null)
            .ToDictionary(pair => pair.Key, pair => Convert.ToString(pair.Value, CultureInfo.InvariantCulture) ?? "");
    }

    // The company's page at Brønnøysund, where registered facts can be checked. Null without an org number.
    private static string? CompanyPage(Company company)
    {
        return company.OrgNumber == "" ? null : BrregLinks.CompanyPage(company.OrgNumber);
    }

    // A clickable link to the company's website (Brønnøysund often stores it without "https://").
    private static string? WebsiteLink(string website)
    {
        if (website == "")
        {
            return null;
        }
        return website.StartsWith("http://") || website.StartsWith("https://") ? website : "https://" + website;
    }

    private static DateOnly Today()
    {
        return DateOnly.FromDateTime(DateTime.Today);
    }

    // Whole years between a date and today, like calculating someone's age.
    private static int YearsSince(DateOnly date)
    {
        var today = Today();
        var years = today.Year - date.Year;

        // If this year's "anniversary" hasn't happened yet, it's one year less.
        if (date.AddYears(years) > today)
        {
            years--;
        }

        return years;
    }
}
