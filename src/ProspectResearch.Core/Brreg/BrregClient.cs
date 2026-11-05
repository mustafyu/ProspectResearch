using System.Net;
using System.Net.Http.Json;
using ProspectResearch.Core.Models;

namespace ProspectResearch.Core.Brreg;

/// <summary>
/// Talks to Brønnøysund's Enhetsregisteret API and turns its answers into Company objects.
/// This is the only class that knows the API's web address and JSON format.
/// Written for the earlier direction's search; not used since E6c. Kept because the side panel's contact
/// section (U3: daglig leder, phone, website) will need its contact lookup, together with Enrichment/.
/// </summary>
public class BrregClient
{
    // "const" means this value never changes.
    private const string BaseUrl = "https://data.brreg.no/enhetsregisteret/api";

    // Who to contact, in order of preference (Brønnøysund's role codes):
    //   DAGL = daglig leder (CEO)
    //   LEDE = styrets leder (board chair), for AS companies without a daglig leder
    //   KONT = kontaktperson (contact person), e.g. for NUF (Norwegian branches of foreign companies)
    //   INNH = innehaver (owner), for sole proprietorships
    private static readonly string[] ContactRoleCodes = { "DAGL", "LEDE", "KONT", "INNH" };

    // HttpClient is .NET's built-in way to call websites from code. This one has our 30-second timeout.
    private readonly HttpClient _http = BrregHttp.CreateClient();

    /// <summary>
    /// Finds active companies in one municipality, in the given industries, with at least a given number of employees.
    /// </summary>
    /// <param name="municipalityNumber">4-digit municipality number, e.g. "0301" for Oslo.</param>
    /// <param name="industryCodes">Industry code prefixes, e.g. "41". Brønnøysund matches every code
    /// that starts with them, so "43" also finds "43.320".</param>
    /// <param name="minEmployees">Skip companies smaller than this.</param>
    /// <param name="maxEmployees">Skip companies bigger than this. Null = no upper limit.</param>
    /// <param name="maxResults">How many companies to return at most (Brønnøysund allows up to 10,000).
    /// They come largest first (most employees), so a limit keeps the biggest ones.</param>
    public async Task<List<Company>> SearchCompaniesAsync(
        string municipalityNumber, List<string> industryCodes, int minEmployees, int? maxEmployees, int maxResults)
    {
        // Brønnøysund wants the codes as one comma-separated text: "41,42,43".
        var codes = string.Join(",", industryCodes.Select(Uri.EscapeDataString));

        var url = $"{BaseUrl}/enheter"
            + $"?naeringskode={codes}"
            + $"&kommunenummer={Uri.EscapeDataString(municipalityNumber)}"
            + $"&fraAntallAnsatte={minEmployees}"
            // Only add an upper limit if there is one ("" adds nothing to the address).
            + (maxEmployees != null ? $"&tilAntallAnsatte={maxEmployees}" : "")
            // Skip companies that are bankrupt (konkurs) or being shut down (avvikling).
            // They can't buy anything, so they should never be on a prospect list.
            + "&konkurs=false"
            + "&underAvvikling=false"
            + "&underTvangsavviklingEllerTvangsopplosning=false"
            // Largest first. Without a sort order Brønnøysund answers alphabetically, so a limit
            // would keep the companies whose names start with "A", not the most relevant ones.
            + "&sort=antallAnsatte,DESC"
            + $"&size={maxResults}";

        var response = await GetJsonAsync<BrregSearchResponse>(url);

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
    /// Finds the best person to contact at a company: the daglig leder if there is one,
    /// otherwise the next role in ContactRoleCodes. Returns null if none of them is registered.
    /// </summary>
    public async Task<ContactPerson?> GetContactPersonAsync(string orgNumber)
    {
        var url = $"{BaseUrl}/enheter/{Uri.EscapeDataString(orgNumber)}/roller";

        // "using" closes the response when we're done with it.
        using var httpResponse = await BrregHttp.GetWithRetryAsync(_http, url);

        // Some units (e.g. foreign companies) have no roles page at all, and Brønnøysund answers
        // 404 "not found". That just means "no contact person", so it shouldn't crash the search.
        if (httpResponse.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        // Any other error (e.g. Brønnøysund is down) still stops with an exception.
        httpResponse.EnsureSuccessStatusCode();

        var response = await httpResponse.Content.ReadFromJsonAsync<BrregRolesResponse>();
        if (response == null)
        {
            return null;
        }

        // Try each role code in order of preference, and return the first active person found.
        foreach (var roleCode in ContactRoleCodes)
        {
            foreach (var group in response.RoleGroups)
            {
                foreach (var role in group.Roles)
                {
                    // Skip other roles, people who have left the role, and roles held by a company.
                    if (role.Type.Code == roleCode && !role.Deregistered && role.Person != null)
                    {
                        return new ContactPerson
                        {
                            Name = FormatPersonName(role.Person.Name),
                            Role = role.Type.Description,
                            LastChanged = group.LastChanged,
                        };
                    }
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
        var response = await GetJsonAsync<BrregMunicipalitiesResponse>(url);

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

    // Downloads JSON (with retries) and fills in the given class from it.
    // "<T>" makes this a generic method: T stands for whichever class you ask for,
    // e.g. GetJsonAsync<BrregSearchResponse>(url). One method then works for every response type.
    private async Task<T?> GetJsonAsync<T>(string url)
    {
        using var response = await BrregHttp.GetWithRetryAsync(_http, url);
        response.EnsureSuccessStatusCode(); // An error answer (after retries) becomes an exception.
        return await response.Content.ReadFromJsonAsync<T>();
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
            // Only name a source when there actually is a website.
            WebsiteSource = string.IsNullOrEmpty(unit.Website) ? "" : DataSources.Brreg,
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
