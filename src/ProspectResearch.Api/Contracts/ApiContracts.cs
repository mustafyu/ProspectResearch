namespace ProspectResearch.Api.Contracts;

// The JSON shapes the API sends and receives: the "contract" between the API and the website.
// They're separate from Core's classes on purpose: Core can change without breaking the website,
// and the website only gets the fields it needs, named the way it wants them.
//
// A "record" is a short way to write a small class that just holds data. This one line:
//   public record MunicipalityDto(string Number, string Name);
// gives a class with two read-only properties, Number and Name, and a constructor that sets them.
// In JSON, the names become camelCase automatically: { "number": "0301", "name": "OSLO" }.

/// <summary>What the website sends to start a search. Only the municipality is required.
/// MaxEmployees null = no upper limit. IndustryCodes null or empty = contractors (41 + 42, see SearchOptions);
/// the website doesn't send it.
/// Language ("no" or "en") is the language the AI writes its reasons in.</summary>
public record StartSearchRequest(
    string MunicipalityNumber,
    int MinEmployees = 10,
    int? MaxEmployees = null,
    int MaxResults = 20,
    string ProductDescription = "",
    List<string>? IndustryCodes = null,
    string Language = "en");

/// <summary>The answer to "start a search": the ID to ask about its progress with.</summary>
public record StartSearchResponse(Guid SearchId);

public record MunicipalityDto(string Number, string Name);

/// <summary>Where a search is at. Result is only filled in when Status is "completed".</summary>
public record SearchStatusResponse(
    Guid SearchId,
    string Status,          // "queued", "running", "completed" or "failed"
    ProgressDto Progress,
    string? Error,          // a message for the user when Status is "failed"
    SearchResultDto? Result);

// Step is a code the website translates (e.g. "contactInfo"); Stage is the same step in English.
public record ProgressDto(string Step, string Stage, int Done, int Total);

/// <summary>The user's AI searches this month (GET /api/searches/usage).</summary>
public record UsageDto(
    int AiSearchesUsed,
    int? AiSearchLimit,         // null = no limit (admins)
    DateTime ResetsAt);         // UTC: when the count starts again (midnight on the 1st, Norwegian time)

/// <summary>One row in "My searches" (GET /api/searches), newest first.</summary>
public record SearchSummaryDto(
    Guid SearchId,
    DateTime CreatedAt,         // UTC (ends with "Z" in JSON); the website shows it in the user's own time
    string Status,              // "queued", "running", "completed" or "failed"
    string MunicipalityNumber,
    string MunicipalityName,    // e.g. "OSLO"; empty if the municipality list couldn't be loaded
    string ProductDescription,  // empty = searched without AI
    int ProspectCount);

public record SearchResultDto(
    List<ProspectDto> Prospects,
    List<string> Warnings,
    CoverageDto Coverage,
    AiUsageDto? Ai);        // null if the AI ranking didn't run

public record CoverageDto(
    int Total, int WithContactPerson, int WithWebsite, int WebsitesFoundOnWeb, int WithEmail, int WithRevenue);

public record AiUsageDto(string Model, long InputTokens, long OutputTokens, decimal EstimatedCostUsd);

/// <summary>One company in the results, best first (Rank 1 = best).</summary>
public record ProspectDto(
    int Rank,
    string OrgNumber,
    string Name,
    int Score,
    string Confidence,      // "high", "medium", "low", or "" if the AI ranking didn't run
    bool? GoodFit,          // null if the AI ranking didn't run
    string IndustryCode,
    string IndustryDescription,
    int EmployeeCount,
    int? FoundedYear,
    string Address,
    string Municipality,
    ContactDto Contact,
    AccountsDto? Accounts,  // null if the company has no accounts we could use
    List<ReasonDto> Reasons,
    List<SignalDto> Signals,
    LinksDto Links);

public record ContactDto(
    string Name, string Role, int? RoleUpdatedYear,
    string Email, string EmailSource,
    string Website, string WebsiteSource);

public record AccountsDto(int Year, long? Revenue, long? PreviousRevenue, double? GrowthPercent, long? Profit);

public record ReasonDto(string Text, List<string> Sources);

/// <summary>One fact about a company. The website writes its own text from Code + Values (in Norwegian or
/// English) and falls back to Text (English) when Code is empty, e.g. in searches saved before facts had codes.</summary>
public record SignalDto(
    string Text,
    int Points,
    string Source,
    string Kind,                        // "fit", "timing", "reach", "risk", or "" (old saved searches)
    string Code,                        // e.g. "growth.fast"; "" in old saved searches
    Dictionary<string, string> Values,  // e.g. { "percent": "25", "fromYear": "2024", "toYear": "2025" }
    DateOnly? Date,                     // e.g. "2025-12-31"; null if the fact has no date
    string? Url,                        // a page where the fact can be checked
    string Reliability);                // "confirmed", "registry", "outdated", or "" (old saved searches)

/// <summary>Ready-to-use links for the website to show.</summary>
public record LinksDto(string Brreg, string LinkedIn, string? Website);
