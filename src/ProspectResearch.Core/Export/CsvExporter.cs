using System.Globalization;
using System.Text;
using ProspectResearch.Core.Brreg;
using ProspectResearch.Core.Models;
using ProspectResearch.Core.Outreach;

namespace ProspectResearch.Core.Export;

/// <summary>
/// Writes prospects as a CSV file: plain text with one row per company and one fact per column,
/// handy for importing into a CRM or another spreadsheet. Unlike the Excel export, there are no
/// multi-line cells, and numbers are plain numbers.
/// </summary>
public static class CsvExporter
{
    // Norwegian Excel expects ";" between columns (because "," is the decimal mark in Norway).
    private const char Separator = ';';

    private static readonly string[] Headers =
    {
        "Rank", "Company", "Org number", "Score", "Confidence", "Good fit",
        "Contact", "Role", "Email", "Website",
        "Industry code", "Industry", "Employees", "Founded",
        "Revenue (NOK)", "Revenue growth (%)", "Profit (NOK)", "Accounts year",
        "Address", "Municipality", "Reasons", "Brønnøysund page", "LinkedIn search",
    };

    /// <summary>
    /// Writes the CSV into a stream, e.g. to send it as a download from the web API.
    /// </summary>
    public static void Export(List<Prospect> prospects, Stream output)
    {
        // UTF-8 with a "BOM" (an invisible marker at the start), so Excel shows ÆØÅ correctly.
        // leaveOpen: true means closing the writer doesn't close the stream, so the caller can still use it.
        using var writer = new StreamWriter(output, new UTF8Encoding(encoderShouldEmitUTF8Identifier: true), leaveOpen: true);

        writer.WriteLine(string.Join(Separator, Headers.Select(Escape)));

        var rank = 1;
        foreach (var prospect in prospects)
        {
            writer.WriteLine(string.Join(Separator, BuildRow(prospect, rank).Select(Escape)));
            rank++;
        }
    }

    // One value per column, in the same order as Headers.
    private static string[] BuildRow(Prospect prospect, int rank)
    {
        var company = prospect.Company;
        var culture = CultureInfo.InvariantCulture;

        return new[]
        {
            rank.ToString(culture),
            company.Name,
            company.OrgNumber,
            prospect.Score.ToString(culture),
            prospect.Confidence,
            prospect.GoodFit == null ? "" : (prospect.GoodFit.Value ? "yes" : "no"),
            company.ContactName,
            company.ContactRole,
            company.Email,
            company.Website,
            company.IndustryCode,
            company.IndustryDescription,
            company.EmployeeCount.ToString(culture),
            company.FoundedDate?.Year.ToString(culture) ?? "",
            company.Revenue?.ToString(culture) ?? "",
            // A whole number ("23"), so it reads the same in Norwegian and English Excel.
            company.RevenueGrowthPercent == null ? "" : Math.Round(company.RevenueGrowthPercent.Value).ToString(culture),
            company.Profit?.ToString(culture) ?? "",
            company.AccountsYear?.ToString(culture) ?? "",
            company.Address,
            company.Municipality,
            string.Join(" | ", prospect.Reasons.Select(r => r.Text)),
            BrregLinks.CompanyPage(company.OrgNumber),
            LinkedInLinks.PeopleSearch(company.ContactName, company.Name),
        };
    }

    // Makes one value safe to put in a CSV cell.
    private static string Escape(string value)
    {
        // A value starting with "=", "+", "-", "@", a tab or a line break could be run as a formula when the
        // file is opened in Excel ("CSV injection"). An apostrophe in front makes Excel treat it as plain text.
        // Plain numbers are left alone, so a loss like "-2000000" stays a number.
        if (value.Length > 0 && "=+-@\t\r".Contains(value[0]) && !IsPlainNumber(value))
        {
            value = "'" + value;
        }

        // Values containing the separator, quotes or line breaks go in quotes, with any quotes inside doubled:
        // Bygg "Nord" AS  →  "Bygg ""Nord"" AS"
        if (value.Contains(Separator) || value.Contains('"') || value.Contains('\n') || value.Contains('\r'))
        {
            return "\"" + value.Replace("\"", "\"\"") + "\"";
        }

        return value;
    }

    // True for numbers like "-2000000" or "-14", the way BuildRow writes them (no spaces, "." as decimal mark).
    private static bool IsPlainNumber(string value)
    {
        return decimal.TryParse(value, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out _);
    }
}
