using ClosedXML.Excel;
using ProspectResearch.Core.Models;
using ProspectResearch.Core.Outreach;

namespace ProspectResearch.Core.Export;

/// <summary>
/// Writes a list of companies to an Excel file, one row per company.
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
        ("Evidence/sources", 40),
        ("Confidence", 12),
    };

    /// <summary>
    /// Creates (or overwrites) an .xlsx file at the given path.
    /// </summary>
    public static void Export(List<Company> companies, string filePath)
    {
        // "using" makes sure the workbook is cleaned up from memory when we're done with it.
        using var workbook = new XLWorkbook();
        var sheet = workbook.Worksheets.Add("Prospects");

        WriteHeaderRow(sheet);

        // Row 1 is the header, so companies start on row 2.
        var row = 2;
        foreach (var company in companies)
        {
            WriteCompanyRow(sheet, row, company);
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

    private static void WriteCompanyRow(IXLWorksheet sheet, int row, Company company)
    {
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

        // Columns 7-9 (why, evidence, confidence) stay empty until the Claude step.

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
}
