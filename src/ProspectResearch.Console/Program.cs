using System.Globalization;
using System.Text;
using ProspectResearch.Core.AI;
using ProspectResearch.Core.Brreg;
using ProspectResearch.Core.Data;
using ProspectResearch.Core.Enrichment;
using ProspectResearch.Core.Export;
using ProspectResearch.Core.Models;
using ProspectResearch.Core.Outreach;
using ProspectResearch.Core.Regions;
using ProspectResearch.Core.Search;

// This file is only the console "screen": it asks questions, hands them to the search
// service in Core, and shows the result. All the real work happens in ProspectSearchService.

// Make the Windows terminal show Norwegian letters (æ, ø, å) correctly.
Console.OutputEncoding = Encoding.UTF8;

// Commands, e.g. "dotnet run --project src/ProspectResearch.Console -- create-admin".
// "args" holds whatever was typed after "--". No args = the normal search below.
// "collect" fetches events (tenders, awards) into the database; the others are admin commands.
if (args.Length > 0 && args[0] == "collect")
{
    await CollectCommand.RunAsync(args);
    return;
}

// "events" lists the collected events in one county (see EventsCommand.cs).
if (args.Length > 0 && args[0] == "events")
{
    await EventsCommand.RunAsync(args);
    return;
}

// "leads" runs the new search for a rental firm (see LeadsCommand.cs).
if (args.Length > 0 && args[0] == "leads")
{
    await LeadsCommand.RunAsync(args);
    return;
}

if (args.Length > 0)
{
    await AdminCommands.RunAsync(args);
    return;
}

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

// Set up: make sure the database is ready, then create the search service with its helpers.
var repository = new CompanyRepository();
await repository.MigrateDatabaseAsync();
var webClient = new PoliteWebClient(); // shared by both finders, so robots.txt rules are only read once per site
var service = new ProspectSearchService(
    new BrregClient(),
    new BrregAccountsClient(),
    repository,
    new WebsiteFinder(webClient),
    new EmailFinder(webClient),
    new ProspectRanker(apiKey));

// Ask what to search for. If Brønnøysund can't be reached, show the friendly message and stop.
List<Municipality> municipalities;
try
{
    municipalities = await service.GetMunicipalitiesAsync();
}
catch (SearchFailedException ex)
{
    Console.WriteLine(ex.Message);
    return;
}
var municipality = AskForMunicipality(municipalities);
var minEmployees = AskForNumber("Minimum employees", defaultValue: 10, min: 0, max: 100_000);
var maxResults = AskForNumber("How many companies", defaultValue: 20, min: 1, max: ProspectSearchService.MaxResultsLimit);

// The AI ranking needs to know what's being sold. Pressing Enter skips it (and costs nothing).
Console.WriteLine("What are you selling? Describe it in a sentence, e.g. \"project-management software for contractors\".");
Console.Write("(Enter = skip AI ranking): ");
var productDescription = ReadAnswer();

var options = new SearchOptions
{
    MunicipalityNumber = municipality.Number,
    MinEmployees = minEmployees,
    MaxResults = maxResults,
    ProductDescription = productDescription,
};

// Run the search.
Console.WriteLine();
Console.WriteLine($"Searching for construction companies in {municipality.Name} ({municipality.Number})...");
Console.WriteLine("(Looking up contact info can take a little while the first time: we visit company websites.)");
SearchResult result;
try
{
    result = await service.SearchAsync(options);
}
catch (SearchFailedException ex)
{
    Console.WriteLine(ex.Message);
    return;
}

var total = result.Prospects.Count;
Console.WriteLine($"Contact info: {result.ContactInfoFromDatabase} reused from database, {result.ContactInfoLookedUp} looked up.");
Console.WriteLine($"Accounts: {result.AccountsFromDatabase} reused from database, {result.AccountsLookedUp} looked up.");
Console.WriteLine($"Saved to database: {result.CompaniesAdded} new, {result.CompaniesUpdated} updated.");
Console.WriteLine($"Coverage: contact person {result.WithContactPerson}/{total}, "
    + $"website {result.WithWebsite}/{total} ({result.WebsitesFoundOnWeb} found on the web), "
    + $"email {result.WithEmail}/{total}, revenue {result.WithRevenue}/{total}.");

// Show what the AI step cost, so every run's cost is visible.
// "0.0000" with InvariantCulture writes e.g. "0.0312" (always with a dot).
if (result.AiRanking != null)
{
    var ai = result.AiRanking;
    var cost = ai.EstimatedCostUsd.ToString("0.0000", CultureInfo.InvariantCulture);
    Console.WriteLine($"AI ranking ({ai.Model}): {ai.InputTokens} input + {ai.OutputTokens} output tokens, about ${cost}.");
}

// Problems with single companies didn't stop the search, but the user should know about them.
foreach (var warning in result.Warnings)
{
    Console.WriteLine($"Warning: {warning}");
}

if (result.Prospects.Count == 0)
{
    Console.WriteLine("No companies matched. Try another municipality or a lower minimum number of employees.");
    return;
}

PrintProspects(result.Prospects);

// Save everything to an Excel file in the "output" folder, with date and time in the name.
// The prospects are already sorted, so the Excel rows come out best-first too.
var filePath = Path.Combine("output", $"prospects-{DateTime.Now:yyyy-MM-dd-HHmm}.xlsx");
ExcelExporter.Export(result.Prospects, filePath);

Console.WriteLine();
Console.WriteLine($"Saved Excel file: {Path.GetFullPath(filePath)}");


// ---- Helper functions ----
// Local functions: small functions that only this file uses. They can sit below the main code.

// Reads one line of input and cleans it up.
// "﻿" is an invisible marker (a "BOM") that PowerShell can put in front of piped input. We remove it,
// then Trim removes spaces at the start and end.
static string ReadAnswer()
{
    var input = Console.ReadLine() ?? "";
    return input.Replace("﻿", "").Trim();
}

// Keeps asking until the user picks exactly one municipality.
// Pressing Enter without typing anything picks Oslo.
static Municipality AskForMunicipality(List<Municipality> municipalities)
{
    // "while (true)" repeats forever. The "return" inside is the only way out.
    while (true)
    {
        Console.Write("Which municipality? Type a name or 4-digit number (Enter = Oslo): ");

        var input = ReadAnswer();
        if (input == "")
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
            Console.WriteLine($"No municipality matches \"{input}\". Try again.");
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

// Keeps asking until the user types a whole number between min and max.
// Pressing Enter without typing anything picks the default.
static int AskForNumber(string question, int defaultValue, int min, int max)
{
    while (true)
    {
        Console.Write($"{question}? (Enter = {defaultValue}): ");

        var input = ReadAnswer();
        if (input == "")
        {
            return defaultValue;
        }

        // int.TryParse tries to turn text into a whole number. If it works, it returns true
        // and puts the number in "number". If not ("abc"), it returns false.
        if (int.TryParse(input, out var number) && number >= min && number <= max)
        {
            return number;
        }

        Console.WriteLine($"Please type a whole number from {min} to {max}.");
    }
}

// One block per prospect: rank and score, company details, then the signals behind the score.
static void PrintProspects(List<Prospect> prospects)
{
    Console.WriteLine($"Found {prospects.Count} companies, best prospects first:");
    Console.WriteLine();

    var rank = 1;
    foreach (var prospect in prospects)
    {
        var company = prospect.Company;
        var contact = company.ContactName == "" ? "(none registered)" : $"{company.ContactName} ({company.ContactRole})";
        var website = company.Website == "" ? "(not found)" : company.Website;
        var email = company.Email == "" ? "(not found)" : company.Email;
        var linkedIn = LinkedInLinks.PeopleSearch(company.ContactName, company.Name);
        // "?." and "??": if there's no founding date, show "?" instead.
        var founded = company.FoundedDate?.Year.ToString() ?? "?";

        Console.WriteLine($"#{rank}  Score {prospect.Score}  {company.Name} ({company.OrgNumber})");
        Console.WriteLine($"    {company.IndustryCode} {company.IndustryDescription} | {company.EmployeeCount} employees | Founded {founded}");
        Console.WriteLine($"    Contact: {contact}");
        Console.WriteLine($"    Website: {website} | Email: {email}");
        if (company.Revenue != null)
        {
            var growth = company.RevenueGrowthPercent == null ? "" : $" ({company.RevenueGrowthPercent:+0;-0;0}%)";
            var profit = company.Profit == null ? "?" : MoneyText.Format(company.Profit.Value);
            Console.WriteLine($"    Revenue {company.AccountsYear}: {MoneyText.Format(company.Revenue.Value)}{growth} | Profit: {profit}");
        }
        Console.WriteLine($"    LinkedIn: {linkedIn}");
        Console.WriteLine("    Signals:");
        foreach (var signal in prospect.Signals)
        {
            // ":+0;-0;0" formats a number with its sign: 3 → "+3", -1 → "-1", 0 → "0".
            Console.WriteLine($"      {signal.Points:+0;-0;0}  {signal.Text}");
        }

        // The AI's reasons, if the AI ranking ran.
        if (prospect.Reasons.Count > 0)
        {
            var fit = prospect.GoodFit == false ? ", not a strong fit" : "";
            Console.WriteLine($"    Why (AI, confidence {prospect.Confidence}{fit}):");
            foreach (var reason in prospect.Reasons)
            {
                Console.WriteLine($"      - {reason.Text}");
            }
        }
        Console.WriteLine();

        rank++;
    }
}
