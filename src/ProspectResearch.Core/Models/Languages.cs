namespace ProspectResearch.Core.Models;

/// <summary>
/// The languages the app supports. They match the website's /no and /en addresses.
/// It lives in Models because several folders use it (Search, AI), like DataSources.
/// </summary>
public static class Languages
{
    public const string Norwegian = "no";
    public const string English = "en";

    public static bool IsSupported(string language)
    {
        return language == Norwegian || language == English;
    }
}
