using System.Net.Http.Json;
using ProspectResearch.Core.Models;

namespace ProspectResearch.Core.Brreg;

/// <summary>
/// Talks to Brønnøysund's Enhetsregisteret API and turns its answers into Company objects.
/// This is the only class that knows the API's web address and JSON format.
/// </summary>
public class BrregClient
{
    // "const" means this value never changes.
    private const string BaseUrl = "https://data.brreg.no/enhetsregisteret/api";

    // Construction industry codes: 41 = buildings, 42 = civil engineering, 43 = specialised trades.
    // Brønnøysund matches every code that starts with these numbers (e.g. 43.320).
    private const string ConstructionIndustryCodes = "41,42,43";

    // Brønnøysund's role code for daglig leder (CEO).
    private const string CeoRoleCode = "DAGL";

    // HttpClient is .NET's built-in way to call websites from code.
    private readonly HttpClient _http = new HttpClient();

    /// <summary>
    /// Searches for companies by name and returns the first match, or null if none was found.
    /// </summary>
    public async Task<Company?> SearchByNameAsync(string name)
    {
        // EscapeDataString makes spaces and ÆØÅ safe to put in a web address.
        var url = $"{BaseUrl}/enheter?navn={Uri.EscapeDataString(name)}&size=1";

        // Download the JSON and fill in our BrregSearchResponse classes from it.
        var response = await _http.GetFromJsonAsync<BrregSearchResponse>(url);

        // "?." means: only continue if the thing on the left is not null.
        var firstUnit = response?.Embedded?.Units.FirstOrDefault();
        if (firstUnit == null)
        {
            return null;
        }

        return ToCompany(firstUnit);
    }

    /// <summary>
    /// Finds construction companies in one municipality with at least a given number of employees.
    /// </summary>
    /// <param name="municipalityNumber">4-digit municipality number, e.g. "0301" for Oslo.</param>
    /// <param name="minEmployees">Skip companies smaller than this.</param>
    /// <param name="maxResults">How many companies to return at most.</param>
    public async Task<List<Company>> SearchConstructionCompaniesAsync(
        string municipalityNumber, int minEmployees, int maxResults)
    {
        var url = $"{BaseUrl}/enheter"
            + $"?naeringskode={ConstructionIndustryCodes}"
            + $"&kommunenummer={Uri.EscapeDataString(municipalityNumber)}"
            + $"&fraAntallAnsatte={minEmployees}"
            // Skip companies that are bankrupt (konkurs) or being shut down (avvikling).
            // They can't buy anything, so they should never be on a prospect list.
            + "&konkurs=false"
            + "&underAvvikling=false"
            + "&underTvangsavviklingEllerTvangsopplosning=false"
            + $"&size={maxResults}";

        var response = await _http.GetFromJsonAsync<BrregSearchResponse>(url);

        // Start with an empty list, then add one Company per result.
        var companies = new List<Company>();
        if (response?.Embedded == null)
        {
            return companies;
        }

        foreach (var unit in response.Embedded.Units)
        {
            companies.Add(ToCompany(unit));
        }

        return companies;
    }

    /// <summary>
    /// Looks up a company's daglig leder (CEO). Returns null if none is registered.
    /// </summary>
    public async Task<string?> GetCeoNameAsync(string orgNumber)
    {
        var url = $"{BaseUrl}/enheter/{Uri.EscapeDataString(orgNumber)}/roller";
        var response = await _http.GetFromJsonAsync<BrregRolesResponse>(url);
        if (response == null)
        {
            return null;
        }

        foreach (var group in response.RoleGroups)
        {
            // "continue" skips to the next group. We only care about daglig leder.
            if (group.Type.Code != CeoRoleCode)
            {
                continue;
            }

            foreach (var role in group.Roles)
            {
                // Skip people who have left the role, and roles held by a company.
                if (!role.Deregistered && role.Person != null)
                {
                    return FormatPersonName(role.Person.Name);
                }
            }
        }

        return null;
    }

    /// <summary>
    /// Gets every Norwegian municipality (about 365) with its number and name.
    /// </summary>
    public async Task<List<Municipality>> GetMunicipalitiesAsync()
    {
        // size=1000 is more than there are municipalities, so we get them all in one call.
        var url = $"{BaseUrl}/kommuner?size=1000";
        var response = await _http.GetFromJsonAsync<BrregMunicipalitiesResponse>(url);

        var municipalities = new List<Municipality>();
        if (response?.Embedded == null)
        {
            return municipalities;
        }

        // Translate each one from Brønnøysund's format into our own Municipality class.
        foreach (var item in response.Embedded.Municipalities)
        {
            municipalities.Add(new Municipality { Number = item.Number, Name = item.Name });
        }

        return municipalities;
    }

    // Translates Brønnøysund's format into our own Company class.
    private static Company ToCompany(BrregUnit unit)
    {
        return new Company
        {
            OrgNumber = unit.OrgNumber,
            Name = unit.Name,
            // "??" means: if the left side is null, use the right side instead.
            EmployeeCount = unit.EmployeeCount ?? 0,
            IndustryCode = unit.IndustryCode?.Code ?? "",
            IndustryDescription = unit.IndustryCode?.Description ?? "",
            Address = FormatAddress(unit.BusinessAddress),
            Municipality = unit.BusinessAddress?.Municipality ?? "",
            Website = unit.Website ?? "",
            FoundedDate = unit.FoundedDate
        };
    }

    // Joins the address parts into one line, e.g. "Peter Møllers vei 8, 0585 OSLO".
    private static string FormatAddress(BrregAddress? address)
    {
        if (address == null)
        {
            return "";
        }

        var street = string.Join(", ", address.Lines);
        return $"{street}, {address.PostalCode} {address.PostalPlace}";
    }

    // Builds "First Middle Last", leaving out the middle name if there is none.
    private static string FormatPersonName(BrregPersonName name)
    {
        if (name.MiddleName == "")
        {
            return $"{name.FirstName} {name.LastName}";
        }

        return $"{name.FirstName} {name.MiddleName} {name.LastName}";
    }
}
