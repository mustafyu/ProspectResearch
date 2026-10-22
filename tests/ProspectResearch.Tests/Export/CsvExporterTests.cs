using System.Text;
using ProspectResearch.Core.Export;
using ProspectResearch.Core.Models;

namespace ProspectResearch.Tests.Export;

/// <summary>
/// Tests for CsvExporter: values that Excel could run as a formula are made harmless ("CSV injection"),
/// while normal values and plain numbers (also negative ones, like a loss) are written as they are.
/// </summary>
public class CsvExporterTests
{
    // Exports one company and returns the CSV row for it (the line after the header), split into columns.
    private static string[] ExportRow(Company company)
    {
        using var stream = new MemoryStream();
        CsvExporter.Export([new Prospect { Company = company }], stream);

        var lines = Encoding.UTF8.GetString(stream.ToArray()).Split("\r\n", StringSplitOptions.RemoveEmptyEntries);
        return lines[1].Split(';');
    }

    // Column numbers, as in CsvExporter's Headers.
    private const int CompanyColumn = 1;
    private const int ProfitColumn = 16;

    [Theory]
    [InlineData("=HYPERLINK(\"http://evil\")")]
    [InlineData("+47 Bygg AS")]
    [InlineData("-Bygg AS")]
    [InlineData("@SUM(A1)")]
    public void ValuesThatLookLikeFormulas_GetAnApostrophe(string name)
    {
        var cell = ExportRow(new Company { Name = name })[CompanyColumn];

        // The apostrophe makes Excel show it as plain text. (A value with quotes inside is also put in quotes.)
        Assert.StartsWith("'", cell.TrimStart('"'));
    }

    [Fact]
    public void NormalNames_AreLeftAlone()
    {
        Assert.Equal("Bygg og Rør AS", ExportRow(new Company { Name = "Bygg og Rør AS" })[CompanyColumn]);
    }

    [Fact]
    public void NegativeNumbers_StayNumbers()
    {
        // A loss must still be a number Excel can add up, not text.
        var row = ExportRow(new Company { Name = "Bygg AS", AccountsYear = 2025, Revenue = 10_000_000, Profit = -2_000_000 });

        Assert.Equal("-2000000", row[ProfitColumn]);
    }
}
