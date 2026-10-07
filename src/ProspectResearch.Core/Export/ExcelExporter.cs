using ClosedXML.Excel;
using ProspectResearch.Core.Models;
using ProspectResearch.Core.Outreach;

namespace ProspectResearch.Core.Export;

/// <summary>
/// Writes a list of prospects to an Excel file, one row per company, in the order given.
/// This is the only class that knows about Excel and ClosedXML.
/// </summary>
public static class ExcelExporter
{
    // The columns of the sheet, in order, with their width in Excel's units (about 1 per character).
    // The last three are filled in later by the Claude ranking step.
    private static readonly (string Header, int Width)[] Columns =
    {
        ("Company", 35),
        ("Org number", 12),
        ("Contact", 25),
        ("Role", 14),
        ("LinkedIn search link", 20),
        ("Company info", 50),
        ("Why they're a good prospect", 50),
        ("Evidence/sources", 70),
        ("Confidence", 12),
    };

    /// <summary>
    /// Creates (or overwrites) an .xlsx file at the given path.
    /// </summary>
    public static void Export(List<Prospect> prospects, string filePath)
    {
        // "using" makes sure the workbook is cleaned up from memory when we're done with it.
        using var workbook = new XLWorkbook();
        var sheet = workbook.Worksheets.Add("Prospects");

        WriteHeaderRow(sheet);

        // Row 1 is the header, so prospects start on row 2, in the order we were given them.
        var row = 2;
        foreach (var prospect in prospects)
        {
            WriteProspectRow(sheet, row, prospect);
            row++;
        }

        // Create the folder if it doesn't exist yet, then save.
        var folder = Path.GetDirectoryName(Path.GetFullPath(filePath));
        if (folder != null)
        {
            Directory.CreateDirectory(folder);
        }

        workbook.SaveAs(filePath);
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
        var hasCeo = company.CeoName != "";
        var linkedInUrl = LinkedInLinks.PeopleSearch(company.CeoName, company.Name);

        sheet.Cell(row, 1).Value = company.Name;
        sheet.Cell(row, 2).Value = company.OrgNumber;
        sheet.Cell(row, 3).Value = company.CeoName;
        sheet.Cell(row, 4).Value = hasCeo ? "Daglig leder" : "";

        // Show short text, but make the cell a clickable link.
        var linkCell = sheet.Cell(row, 5);
        linkCell.Value = "Search LinkedIn";
        linkCell.SetHyperlink(new XLHyperlink(linkedInUrl));

        sheet.Cell(row, 6).Value = BuildCompanyInfo(company);

        // Column 7 (why) and 9 (confidence) stay empty until the Claude step.
        sheet.Cell(row, 8).Value = BuildEvidence(prospect);

        // Wrap long text onto several lines, and align everything to the top of the cell.
        sheet.Row(row).Style.Alignment.WrapText = true;
        sheet.Row(row).Style.Alignment.Vertical = XLAlignmentVerticalValues.Top;
    }

    // Short summary of the company, one fact per line.
    // "\n" starts a new line inside the cell.
    private static string BuildCompanyInfo(Company company)
    {
        var website = company.Website == "" ? "(no website)" : company.Website;

        return $"{company.IndustryCode} {company.IndustryDescription}\n"
            + $"{company.EmployeeCount} employees\n"
            + $"{company.Address}\n"
            + $"Website: {website}";
    }

    // The score, then one signal per line with its points and source, e.g.
    //   Score: 6
    //   +3 Large company: 85 employees (Brønnøysundregistrene)
    private static string BuildEvidence(Prospect prospect)
    {
        var lines = new List<string> { $"Score: {prospect.Score}" };

        foreach (var signal in prospect.Signals)
        {
            // ":+0;-0;0" shows the sign: 3 → "+3", -1 → "-1".
            lines.Add($"{signal.Points:+0;-0;0} {signal.Text} ({signal.Source})");
        }

        // Join the lines into one text, with a line break between each.
        return string.Join("\n", lines);
    }
}
