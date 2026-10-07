namespace ProspectResearch.Core.Search;

/// <summary>
/// Thrown when a search can't be done at all, e.g. Brønnøysund is down or there's no internet.
/// Its Message is written for the user, so the app can show it as it is (a console line, or a
/// message on the web page) instead of a technical error.
/// </summary>
// ": Exception" makes this a kind of Exception, so it can be thrown and caught like any other.
public class SearchFailedException : Exception
{
    // ": base(message, innerException)" passes both on to Exception's own constructor.
    // The inner exception keeps the technical details, for debugging.
    public SearchFailedException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
