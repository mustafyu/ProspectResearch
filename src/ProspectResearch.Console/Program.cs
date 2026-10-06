using System.Text;
using ProspectResearch.Core.Brreg;
using ProspectResearch.Core.Data;
using ProspectResearch.Core.Export;
using ProspectResearch.Core.Outreach;

// Make the Windows terminal show Norwegian letters (æ, ø, å) correctly.
Console.OutputEncoding = Encoding.UTF8;

// Read the Claude API key from the Windows environment variable.
// Check it first, so we stop early instead of failing after fetching all the companies.
// Never print the key itself.
var apiKey = Environment.GetEnvironmentVariable("ANTHROPIC_API_KEY");
if (string.IsNullOrEmpty(apiKey))
{
    Console.WriteLine("ANTHROPIC_API_KEY is not set. Set it as an environment variable and try again.");
    return; // "return" here stops the whole program.
}
Console.WriteLine("Claude API key found.");

// Create the database, or update its layout, before we use it.
var repository = new CompanyRepository();
await repository.MigrateDatabaseAsync();

// Find construction companies in Oslo (municipality 0301) with at least 10 employees.
var brreg = new BrregClient();
var companies = await brreg.SearchConstructionCompaniesAsync(
    municipalityNumber: "0301", minEmployees: 10, maxResults: 20);

// The search doesn't include roles, so look up the CEO for each company separately.
foreach (var company in companies)
{
    company.CeoName = await brreg.GetCeoNameAsync(company.OrgNumber) ?? "";
}

// Save to the database: new companies are added, ones we already had are updated.
var (added, updated) = await repository.SaveAsync(companies);
Console.WriteLine($"Saved to database: {added} new, {updated} updated.");

Console.WriteLine($"Found {companies.Count} companies:");
Console.WriteLine();

// Four lines per company: name and org number, details, website, then LinkedIn link.
foreach (var company in companies)
{
    var ceo = company.CeoName == "" ? "(no CEO registered)" : company.CeoName;
    var website = company.Website == "" ? "(no website registered)" : company.Website;
    var linkedIn = LinkedInLinks.PeopleSearch(company.CeoName, company.Name);

    Console.WriteLine($"{company.Name} ({company.OrgNumber})");
    Console.WriteLine($"    {company.IndustryCode} {company.IndustryDescription} | {company.EmployeeCount} employees | CEO: {ceo}");
    Console.WriteLine($"    Website: {website}");
    Console.WriteLine($"    LinkedIn: {linkedIn}");
}

// Save everything to an Excel file in the "output" folder, with date and time in the name.
var filePath = Path.Combine("output", $"prospects-{DateTime.Now:yyyy-MM-dd-HHmm}.xlsx");
ExcelExporter.Export(companies, filePath);

Console.WriteLine();
Console.WriteLine($"Saved Excel file: {Path.GetFullPath(filePath)}");
