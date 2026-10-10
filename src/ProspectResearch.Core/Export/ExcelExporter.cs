using ClosedXML.Excel;
using ProspectResearch.Core.Brreg;
using ProspectResearch.Core.Models;
using ProspectResearch.Core.Outreach;

namespace ProspectResearch.Core.Export;

/// <summary>
/// Writes a list of prospects to an Excel file, one row per company, in the order given.
/// This is the only class that knows about Excel and ClosedXML.
/// </summary>
public static class ExcelExporter
{
    // Shown instead of an empty cell, so the reader knows we checked and found nothing.
    private const string NotRegistered = "Not registered";

    // The columns of the sheet, in order, with their width in Excel's units (about 1 per character).
    // "Why" and "Confidence" are filled in later by the Claude ranking step.
    private static readonly (string Header, int Width)[] Columns =
    {
        ("Company", 35),
        ("Org number", 12),
        ("Score", 8),
        ("Contact", 25),
        ("Role", 24),
        ("Email", 28),
        ("LinkedIn search link", 18),
        ("Company info", 45),
        ("Why they're a good prospect", 50),
        ("Evidence/sources", 60),
        ("Confidence", 12),
    };

    /// <summary>
    /// Creates (or overwrites) an .xlsx file at the given path.
    /// </summary>
    public static void Export(List<Prospect> prospects, string filePath)
    {
        // Create the folder if it doesn't exist yet, then save.
        var folder = Path.GetDirectoryName(Path.GetFullPath(filePath));
        if (folder != null)
        {
            Directory.CreateDirectory(folder);
        }

        using var workbook = BuildWorkbook(prospects);
        workbook.SaveAs(filePath);
    }

    /// <summary>
    /// Writes the .xlsx file into a stream instead of a file, e.g. to send it as a download from the web API.
    /// A "stream" is a flow of bytes: it can go to a file, to memory, or over the internet.
    /// </summary>
    public static void Export(List<Prospect> prospects, Stream output)
    {
        using var workbook = BuildWorkbook(prospects);
        workbook.SaveAs(output);
    }

    // Builds the whole workbook in memory. Both Export methods above use it.
    private static XLWorkbook BuildWorkbook(List<Prospect> prospects)
    {
        var workbook = new XLWorkbook();
        var sheet = workbook.Worksheets.Add("Prospects");

        WriteHeaderRow(sheet);

        // Row 1 is the header, so prospects start on row 2, in the order we were given them.
        var row = 2;
        foreach (var prospect in prospects)
        {
            WriteProspectRow(sheet, row, prospect);
            row++;
        }

        // Add filter/sort buttons to the header row, covering every row we wrote.
        sheet.Range(1, 1, row - 1, Columns.Length).SetAutoFilter();

        return workbook;
    }

    private static void WriteHeaderRow(IXLWorksheet sheet)
    {
        // Excel counts columns from 1, so we add 1 to the list position (which counts from 0).
        for (var i = 0; i < Columns.Length; i++)
        {
            sheet.Cell(1, i + 1).Value = Columns[i].Header;
            sheet.Column(i + 1).Width = Columns[i].Width;
        }

        sheet.Row(1).Style.Font.Bold = true;

        // Keep the header visible when scrolling down.
        sheet.SheetView.FreezeRows(1);
    }

    private static void WriteProspectRow(IXLWorksheet sheet, int row, Prospect prospect)
    {
        var company = prospect.Company;
        var hasContact = company.ContactName != "";

        // "col++" uses the current column number, then moves on to the next one.
        // So the cells below are written in exactly the same order as the Columns list above.
        var col = 1;

        sheet.Cell(row, col++).Value = company.Name;

        // The org number links to the company's Brønnøysund page: that's where our facts come from.
        var orgCell = sheet.Cell(row, col++);
        orgCell.Value = company.OrgNumber;
        orgCell.SetHyperlink(new XLHyperlink(BrregLinks.CompanyPage(company.OrgNumber)));

        // The score is stored as a number (not text), so Excel can sort and filter it.
        var scoreCell = sheet.Cell(row, col++);
        scoreCell.Value = prospect.Score;
        scoreCell.Style.Font.Bold = true;
        scoreCell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

        sheet.Cell(row, col++).Value = hasContact ? company.ContactName : NotRegistered;
        sheet.Cell(row, col++).Value = hasContact ? BuildRoleText(company) : "";

        // The email links to "mailto:", so clicking it opens a new email to that address.
        var emailCell = sheet.Cell(row, col++);
        if (company.Email != "")
        {
            emailCell.Value = company.Email;
            emailCell.SetHyperlink(new XLHyperlink("mailto:" + company.Email));
        }
        else
        {
            emailCell.Value = "Not found";
        }

        // Show short text, but make the cell a clickable link.
        var linkCell = sheet.Cell(row, col++);
        linkCell.Value = "Search LinkedIn";
        linkCell.SetHyperlink(new XLHyperlink(LinkedInLinks.PeopleSearch(company.ContactName, company.Name)));

        sheet.Cell(row, col++).Value = BuildCompanyInfo(company);

        // "Why" and "Confidence" come from the AI ranking. They stay empty if it didn't run.
        sheet.Cell(row, col++).Value = BuildWhyText(prospect);

        sheet.Cell(row, col++).Value = BuildEvidence(prospect);

        // Capitalise the first letter: "high" → "High".
        sheet.Cell(row, col++).Value = prospect.Confidence == ""
            ? ""
            : char.ToUpper(prospect.Confidence[0]) + prospect.Confidence[1..];

        // Wrap long text onto several lines, and align everything to the top of the cell.
        sheet.Row(row).Style.Alignment.WrapText = true;
        sheet.Row(row).Style.Alignment.Vertical = XLAlignmentVerticalValues.Top;
    }

    // Short summary of the company, one fact per line ("\n" starts a new line inside the cell).
    private static string BuildCompanyInfo(Company company)
    {
        var employees = company.EmployeeCount > 0 ? company.EmployeeCount.ToString() : NotRegistered;
        var founded = company.FoundedDate?.Year.ToString() ?? NotRegistered;

        var lines = new List<string>
        {
            $"{company.IndustryCode} {company.IndustryDescription}",
            $"Employees: {employees}",
            $"Founded: {founded}",
            $"Revenue: {BuildRevenueText(company)}",
            $"Profit: {BuildProfitText(company)}",
            $"Address: {OrNotRegistered(company.Address)}",
            $"Website: {BuildWebsiteText(company)}",
        };

        return string.Join("\n", lines);
    }

    // E.g. "NOK 10.1 bn (2025, +23% from 2024)", or "Not registered".
    private static string BuildRevenueText(Company company)
    {
        if (company.Revenue == null)
        {
            return NotRegistered;
        }

        var text = $"{MoneyText.Format(company.Revenue.Value)} ({company.AccountsYear}";
        if (company.RevenueGrowthPercent != null)
        {
            text += $", {company.RevenueGrowthPercent:+0;-0;0}% from {company.AccountsYear - 1}";
        }

        return text + ")";
    }

    // E.g. "NOK 844 M (2025)". A loss shows as a negative amount.
    private static string BuildProfitText(Company company)
    {
        return company.Profit == null
            ? NotRegistered
            : $"{MoneyText.Format(company.Profit.Value)} ({company.AccountsYear})";
    }

    // E.g. "Daglig leder" and, on the next line, "Brønnøysund, updated 2018".
    // An old year warns the salesperson that the registration may be out of date.
    private static string BuildRoleText(Company company)
    {
        var updated = company.ContactRoleUpdated == null
            ? "Brønnøysund"
            : $"Brønnøysund, updated {company.ContactRoleUpdated.Value.Year}";

        return $"{company.ContactRole}\n({updated})";
    }

    // The website, plus a note when we found it ourselves rather than in Brønnøysund.
    private static string BuildWebsiteText(Company company)
    {
        if (company.Website == "")
        {
            return "Not found";
        }

        return company.WebsiteSource == DataSources.WebsiteGuess
            ? $"{company.Website} (found on the web, org.nr verified)"
            : company.Website;
    }

    // The AI's reasons, numbered, each with the sources of the signals it's based on, e.g.
    //   1. Revenue grew 23% to NOK 10.1 bn, so they're taking on more projects. [Regnskapsregisteret (...)]
    private static string BuildWhyText(Prospect prospect)
    {
        var lines = new List<string>();

        if (prospect.GoodFit == false)
        {
            lines.Add("Not a strong fit for your product:");
        }

        var number = 1;
        foreach (var reason in prospect.Reasons)
        {
            var sources = string.Join(", ", reason.Evidence.Select(s => s.Source).Distinct());
            lines.Add($"{number}. {reason.Text} [{sources}]");
            number++;
        }

        return string.Join("\n", lines);
    }

    // The signals as short bullets: "•" for strengths, "–" for weaknesses.
    // The points are left out (the Score column has the total), and the source is named once at the end.
    private static string BuildEvidence(Prospect prospect)
    {
        var lines = prospect.Signals
            .Select(s => (s.Points > 0 ? "• " : "– ") + s.Text)
            .ToList();

        if (lines.Count == 0)
        {
            lines.Add("No signals found");
        }

        // Distinct: each source only once, even if many signals came from it.
        var sources = prospect.Signals.Select(s => s.Source).Distinct();
        lines.Add("");
        lines.Add($"Source: {string.Join(", ", sources)} (click the org number to check)");

        return string.Join("\n", lines);
    }

    // Returns the text, or "Not registered" if it's empty.
    private static string OrNotRegistered(string value)
    {
        return value == "" ? NotRegistered : value;
    }
}
