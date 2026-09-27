using System.Text;
using ProspectResearch.Core;

// Make the Windows terminal show Norwegian letters (æ, ø, å) correctly.
Console.OutputEncoding = Encoding.UTF8;

// Find construction companies in Oslo (municipality 0301) with at least 10 employees.
var brreg = new BrregClient();
var companies = await brreg.SearchConstructionCompaniesAsync(
    municipalityNumber: "0301", minEmployees: 10, maxResults: 20);

// The search doesn't include roles, so look up the CEO for each company separately.
foreach (var company in companies)
{
    company.CeoName = await brreg.GetCeoNameAsync(company.OrgNumber) ?? "";
}

Console.WriteLine($"Found {companies.Count} companies:");
Console.WriteLine();

// Two lines per company: name and org number, then details.
foreach (var company in companies)
{
    var ceo = company.CeoName == "" ? "(no CEO registered)" : company.CeoName;

    Console.WriteLine($"{company.Name} ({company.OrgNumber})");
    Console.WriteLine($"    {company.IndustryCode} {company.IndustryDescription} | {company.EmployeeCount} employees | CEO: {ceo}");
}
