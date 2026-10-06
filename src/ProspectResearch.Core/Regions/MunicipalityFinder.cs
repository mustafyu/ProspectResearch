using ProspectResearch.Core.Models;

namespace ProspectResearch.Core.Regions;

/// <summary>
/// Finds municipalities from what a user types: a name ("bergen", "Bergen") or a number ("4601").
/// It doesn't fetch anything itself; you give it the list of municipalities to search in.
/// </summary>
public static class MunicipalityFinder
{
    /// <summary>
    /// Returns every municipality that matches the search. Usually that's one, but it can be:
    /// - none, if nothing matches,
    /// - several, if the name exists more than once (Norway has two Herøy and two Våler),
    ///   or if the search is the start of several names.
    /// </summary>
    public static List<Municipality> Find(List<Municipality> municipalities, string search)
    {
        // Trim removes spaces at the start and end, e.g. "  bergen " → "bergen".
        search = search.Trim();
        if (search == "")
        {
            return new List<Municipality>();
        }

        // 1. A 4-digit number: look it up by number.
        if (search.Length == 4 && search.All(char.IsDigit))
        {
            return municipalities.Where(m => m.Number == search).ToList();
        }

        // 2. The exact name, ignoring capital letters ("bergen" matches "BERGEN").
        var exactMatches = municipalities
            .Where(m => string.Equals(m.Name, search, StringComparison.OrdinalIgnoreCase))
            .ToList();
        if (exactMatches.Count > 0)
        {
            return exactMatches;
        }

        // 3. Otherwise, names that start with the search ("aurskog" matches "AURSKOG-HØLAND").
        return municipalities
            .Where(m => m.Name.StartsWith(search, StringComparison.OrdinalIgnoreCase))
            .ToList();
    }
}
