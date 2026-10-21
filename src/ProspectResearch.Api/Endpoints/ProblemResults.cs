namespace ProspectResearch.Api.Endpoints;

/// <summary>
/// Error answers in the standard "problem details" JSON format, plus our "codes" list that the website
/// translates, e.g. { "status": 429, "title": "...", "codes": ["monthlyLimitReached"] }.
/// All endpoints use this for errors with codes, so they all look the same to the website.
/// </summary>
public static class ProblemResults
{
    /// <summary>An error answer with this HTTP status, an English title (for developers) and the codes.</summary>
    public static IResult WithCodes(int status, string title, IEnumerable<string> codes)
    {
        return Results.Problem(
            statusCode: status,
            title: title,
            extensions: new Dictionary<string, object?> { ["codes"] = codes.ToList() });
    }
}
