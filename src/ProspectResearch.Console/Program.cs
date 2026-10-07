using System.Text;
using ProspectResearch.Core.Brreg;
using ProspectResearch.Core.Data;
using ProspectResearch.Core.Export;
using ProspectResearch.Core.Models;
using ProspectResearch.Core.Outreach;
using ProspectResearch.Core.Regions;
using ProspectResearch.Core.Signals;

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

// Ask which municipality to search in.
var brreg = new BrregClient();
var municipalities = await brreg.GetMunicipalitiesAsync();
var municipality = AskForMunicipality(municipalities);

// Find construction companies there with at least 10 employees.
Console.WriteLine($"Searching for construction companies in {municipality.Name} ({municipality.Number})...");
var companies = await brreg.SearchConstructionCompaniesAsync(
    municipalityNumber: municipality.Number, minEmployees: 10, maxResults: 20);

// The search doesn't include roles, so we need the CEO for each company separately.
// Use the name saved in the database when we have one, and only ask Brønnøysund for the rest.
// That saves one web request for every company we already know.
var savedCeoNames = await repository.GetSavedCeoNamesAsync(companies.Select(c => c.OrgNumber).ToList());
var fetchedCount = 0;
foreach (var company in companies)
{
    if (savedCeoNames.TryGetValue(company.OrgNumber, out var savedName))
    {
        company.CeoName = savedName;
    }
    else
    {
        company.CeoName = await brreg.GetCeoNameAsync(company.OrgNumber) ?? "";
        fetchedCount++;
    }
}
Console.WriteLine($"CEO names: {companies.Count - fetchedCount} from database, {fetchedCount} fetched from Brønnøysund.");

// Save to the database: new companies are added, ones we already had are updated.
var (added, updated) = await repository.SaveAsync(companies);
Console.WriteLine($"Saved to database: {added} new, {updated} updated.");

// Turn each company into a prospect with its signals, then sort the best score first.
// Select:            make one Prospect from each company.
// OrderByDescending: sort from highest to lowest score.
var prospects = companies
    .Select(c => new Prospect { Company = c, Signals = SignalDetector.Detect(c) })
    .OrderByDescending(p => p.Score)
    .ToList();

Console.WriteLine($"Found {prospects.Count} companies, best prospects first:");
Console.WriteLine();

// One block per prospect: rank and score, company details, then the signals behind the score.
var rank = 1;
foreach (var prospect in prospects)
{
    var company = prospect.Company;
    var ceo = company.CeoName == "" ? "(no CEO registered)" : company.CeoName;
    var website = company.Website == "" ? "(no website registered)" : company.Website;
    var linkedIn = LinkedInLinks.PeopleSearch(company.CeoName, company.Name);
    // "?." and "??": if there's no founding date, show "?" instead.
    var founded = company.FoundedDate?.Year.ToString() ?? "?";

    Console.WriteLine($"#{rank}  Score {prospect.Score}  {company.Name} ({company.OrgNumber})");
    Console.WriteLine($"    {company.IndustryCode} {company.IndustryDescription} | {company.EmployeeCount} employees | Founded {founded} | CEO: {ceo}");
    Console.WriteLine($"    Website: {website}");
    Console.WriteLine($"    LinkedIn: {linkedIn}");
    Console.WriteLine("    Signals:");
    foreach (var signal in prospect.Signals)
    {
        // ":+0;-0;0" formats a number with its sign: 3 → "+3", -1 → "-1", 0 → "0".
        Console.WriteLine($"      {signal.Points:+0;-0;0}  {signal.Text}");
    }
    Console.WriteLine();

    rank++;
}

// Save everything to an Excel file in the "output" folder, with date and time in the name.
// The prospects are already sorted, so the Excel rows come out best-first too.
var filePath = Path.Combine("output", $"prospects-{DateTime.Now:yyyy-MM-dd-HHmm}.xlsx");
ExcelExporter.Export(prospects, filePath);

Console.WriteLine();
Console.WriteLine($"Saved Excel file: {Path.GetFullPath(filePath)}");


// ---- Helper functions ----
// Local functions: small functions that only this file uses. They can sit below the main code.

// Keeps asking until the user picks exactly one municipality.
// Pressing Enter without typing anything picks Oslo.
static Municipality AskForMunicipality(List<Municipality> municipalities)
{
    // "while (true)" repeats forever. The "return" inside is the only way out.
    while (true)
    {
        Console.Write("Which municipality? Type a name or 4-digit number (Enter = Oslo): ");

        // ReadLine waits for the user to type and press Enter. "?? """ handles the rare case of no input at all.
        var input = Console.ReadLine() ?? "";
        if (input.Trim() == "")
        {
            input = "0301";
        }

        var matches = MunicipalityFinder.Find(municipalities, input);

        if (matches.Count == 1)
        {
            return matches[0]; // Exactly one match: done. [0] means "the first item in the list".
        }

        if (matches.Count == 0)
        {
            Console.WriteLine($"No municipality matches \"{input.Trim()}\". Try again.");
            continue;
        }

        // Several matches, e.g. two Herøy. Show them and ask again, this time for the number.
        Console.WriteLine("Several municipalities match. Type the number of the one you mean:");
        foreach (var match in matches)
        {
            Console.WriteLine($"    {match.Number}  {match.Name}");
        }
    }
}
