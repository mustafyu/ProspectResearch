using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Caching.Memory;
using ProspectResearch.Api.Contracts;
using ProspectResearch.Api.Searches;
using ProspectResearch.Core.Accounts;
using ProspectResearch.Core.Export;
using ProspectResearch.Core.History;
using ProspectResearch.Core.Models;
using ProspectResearch.Core.Search;
using ProspectResearch.Core.Usage;

namespace ProspectResearch.Api.Endpoints;

/// <summary>
/// All the API's addresses ("endpoints") and what each one does:
///   GET  /api/municipalities          all municipalities, for the search form
///   GET  /api/searches                my searches, newest first ("My searches")
///   GET  /api/searches/usage          my AI searches this month, and my limit
///   POST /api/searches                start a search (it runs in the background), returns its ID
///   GET  /api/searches/{id}           progress, and the results once it's done
///   GET  /api/searches/{id}/excel     the results as an Excel file
///   GET  /api/searches/{id}/csv       the results as a CSV file
/// The /api/searches endpoints need a logged-in user (401 otherwise), and each user only sees their own
/// searches: someone else's search answers 404, exactly like one that doesn't exist.
/// Searches with AI count against a monthly limit (AiUsageService); at the limit, starting one answers 429.
/// Each user can have at most MaxActiveSearchesPerUser searches waiting or running (429 otherwise),
/// because searches run one at a time: one person mustn't make everyone else wait.
/// Every search is saved in the database (SearchHistory). While it runs, its live progress is in memory
/// (SearchJobStore); once it's done, it's read from the database, also after the API restarts.
/// </summary>
public static class ProspectEndpoints
{
    // How many searches one user can have waiting or running at the same time.
    private const int MaxActiveSearchesPerUser = 2;

    // Error code when a user already has that many (the website shows its own translated text).
    private const string TooManyActiveSearches = "tooManyActiveSearches";

    // "this WebApplication app" makes this an extension method: Program.cs can call it as
    // app.MapProspectEndpoints(), as if it were one of WebApplication's own methods.
    public static void MapProspectEndpoints(this WebApplication app)
    {
        // All addresses below start with "/api".
        var api = app.MapGroup("/api");

        // Open to everyone: it's public register data.
        api.MapGet("/municipalities", GetMunicipalitiesAsync);

        // RequireAuthorization: only logged-in users. Without a valid login cookie the answer is 401.
        var searches = api.MapGroup("/searches").RequireAuthorization();
        searches.MapGet("/", ListSearchesAsync);
        searches.MapGet("/usage", GetUsageAsync);
        searches.MapPost("/", StartSearchAsync);
        // "{id:guid}" means this part of the address is the search ID, and it must look like a Guid.
        searches.MapGet("/{id:guid}", GetSearchAsync);
        searches.MapGet("/{id:guid}/excel", DownloadExcelAsync);
        searches.MapGet("/{id:guid}/csv", DownloadCsvAsync);
    }

    // ASP.NET Core fills in the parameters itself: services it knows (like ProspectSearchService),
    // values from the address (like id) and the JSON body (like StartSearchRequest).
    // IResult is "an HTTP answer": Results.Ok(...) = 200 with JSON, Results.NotFound() = 404, and so on.
    // ClaimsPrincipal "caller" is whoever is calling, built from the login cookie.
    // UserManager.GetUserId reads their user ID from it.

    private static async Task<IResult> GetMunicipalitiesAsync(ProspectSearchService service, IMemoryCache cache)
    {
        try
        {
            var result = (await LoadMunicipalitiesAsync(service, cache))
                .OrderBy(m => m.Name)
                .Select(m => new MunicipalityDto(m.Number, m.Name));

            return Results.Ok(result);
        }
        catch (SearchFailedException ex)
        {
            // 503 = "service unavailable": something we depend on is down. "detail" holds the message for the user.
            return Results.Problem(detail: ex.Message, statusCode: StatusCodes.Status503ServiceUnavailable);
        }
    }

    private static async Task<IResult> ListSearchesAsync(
        ClaimsPrincipal caller, UserManager<AppUser> users, SearchHistory history, ProspectSearchService service, IMemoryCache cache)
    {
        var searches = await history.ListOwnedAsync(users.GetUserId(caller)!);

        // The list shows municipality names, but searches only store the number. If Brønnøysund is down,
        // the list still works, just without names (the website shows the number instead).
        Dictionary<string, string> names;
        try
        {
            names = (await LoadMunicipalitiesAsync(service, cache)).ToDictionary(m => m.Number, m => m.Name);
        }
        catch (SearchFailedException)
        {
            names = new();
        }

        return Results.Ok(searches.Select(s => ContractMapper.ToDto(s, names.GetValueOrDefault(s.MunicipalityNumber, ""))));
    }

    private static async Task<IResult> GetUsageAsync(ClaimsPrincipal caller, UserManager<AppUser> users, AiUsageService aiUsage)
    {
        // GetUserAsync loads the logged-in user from the database (null if the account no longer exists).
        var user = await users.GetUserAsync(caller);
        if (user == null)
        {
            return Results.Unauthorized();
        }

        var usage = await aiUsage.GetUsageAsync(user);
        return Results.Ok(new UsageDto(usage.Used, usage.Limit, usage.ResetsAtUtc));
    }

    private static async Task<IResult> StartSearchAsync(
        StartSearchRequest request,
        ClaimsPrincipal caller,
        UserManager<AppUser> users,
        AiUsageService aiUsage,
        SearchHistory history,
        SearchJobStore store,
        SearchQueue queue,
        ProspectSearchService service,
        IMemoryCache cache)
    {
        var options = new SearchOptions
        {
            MunicipalityNumber = request.MunicipalityNumber ?? "",
            MinEmployees = request.MinEmployees,
            MaxEmployees = request.MaxEmployees,
            MaxResults = request.MaxResults,
            // Trimmed, so only spaces counts as empty: that's a free search without AI, like the search itself treats it.
            ProductDescription = (request.ProductDescription ?? "").Trim(),
            Language = request.Language ?? "en",
        };

        // "is { Count: > 0 }" checks "is not null and has at least one item". Otherwise keep the default codes.
        if (request.IndustryCodes is { Count: > 0 })
        {
            options.IndustryCodes = request.IndustryCodes;
        }

        // Check the options now, so the website gets "400 Bad Request" with a clear message
        // immediately, instead of a search that fails later in the background.
        try
        {
            ProspectSearchService.Validate(options);
        }
        catch (ArgumentException ex)
        {
            return Results.Problem(detail: ex.Message, statusCode: StatusCodes.Status400BadRequest);
        }

        // Validate only checks that the number has 4 digits; check it's a real municipality too
        // (e.g. "9999" isn't). If Brønnøysund can't be reached right now, skip this check: the search
        // itself then fails with a clear message.
        try
        {
            var municipalities = await LoadMunicipalitiesAsync(service, cache);
            if (!municipalities.Any(m => m.Number == options.MunicipalityNumber))
            {
                return Results.Problem(
                    detail: $"There's no municipality with the number {options.MunicipalityNumber}.",
                    statusCode: StatusCodes.Status400BadRequest);
            }
        }
        catch (SearchFailedException)
        {
            // Brønnøysund is down: no list to check against. Carry on (see the comment above).
        }

        // The logged-in user, from the database (null if the account was deleted while the cookie still works).
        var user = await users.GetUserAsync(caller);
        if (user == null)
        {
            return Results.Unauthorized();
        }

        // Searches run one at a time for everyone, so one user can't queue up a long line of them.
        if (store.CountActiveFor(user.Id) >= MaxActiveSearchesPerUser)
        {
            return ProblemResults.WithCodes(
                StatusCodes.Status429TooManyRequests,
                $"You already have {MaxActiveSearchesPerUser} searches waiting or running. Wait for one to finish.",
                [TooManyActiveSearches]);
        }

        // Searches with AI cost money, so they count against the monthly limit. Without AI they're free.
        if (options.ProductDescription != "")
        {
            var usage = await aiUsage.GetUsageAsync(user);
            if (!usage.CanStartAiSearch)
            {
                // 429 = "too many requests". Nothing is started, so nothing is charged.
                return ProblemResults.WithCodes(
                    StatusCodes.Status429TooManyRequests,
                    "You've used all your AI searches this month.",
                    [UsageErrors.MonthlyLimitReached]);
            }
        }

        // The search belongs to whoever started it.
        var job = new SearchJob(options, user.Id);

        // Save it first, so it's in "My searches" (and survives a restart) from the very start.
        await history.AddAsync(job.Id, job.OwnerUserId, options);
        store.Add(job);
        queue.Enqueue(job);

        // 202 = "accepted": the work has started but isn't finished. The address says where to follow it.
        return Results.Accepted($"/api/searches/{job.Id}", new StartSearchResponse(job.Id));
    }

    private static async Task<IResult> GetSearchAsync(
        Guid id, ClaimsPrincipal caller, UserManager<AppUser> users, SearchJobStore store, SearchHistory history)
    {
        var userId = users.GetUserId(caller);

        // Still waiting or running: the live job in memory has the latest progress.
        var job = store.GetOwnedBy(id, userId);
        if (job != null)
        {
            return Results.Ok(ContractMapper.ToStatusResponse(job));
        }

        // Finished (or cut off by a restart): read it from the database. Only the caller's own search,
        // so someone else's gives 404, like a search that doesn't exist.
        var saved = await history.GetOwnedAsync(id, userId);
        return saved == null ? Results.NotFound() : Results.Ok(ContractMapper.ToStatusResponse(saved));
    }

    private static async Task<IResult> DownloadExcelAsync(
        Guid id, ClaimsPrincipal caller, UserManager<AppUser> users, SearchHistory history)
    {
        // Downloads are made from the saved result, so they work as long as the search is saved.
        var saved = await history.GetOwnedAsync(id, users.GetUserId(caller));
        var result = saved?.ReadResult();
        if (saved == null || result == null)
        {
            return Results.NotFound(); // not theirs, doesn't exist, or not finished yet
        }

        // Build the file in memory, then send it. "Position = 0" rewinds to the start before sending.
        var stream = new MemoryStream();
        ExcelExporter.Export(result.Prospects, stream);
        stream.Position = 0;

        // The content type tells the browser what kind of file it is.
        const string excelType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
        return Results.File(stream, excelType, FileName(saved, "xlsx"));
    }

    private static async Task<IResult> DownloadCsvAsync(
        Guid id, ClaimsPrincipal caller, UserManager<AppUser> users, SearchHistory history)
    {
        var saved = await history.GetOwnedAsync(id, users.GetUserId(caller));
        var result = saved?.ReadResult();
        if (saved == null || result == null)
        {
            return Results.NotFound();
        }

        var stream = new MemoryStream();
        CsvExporter.Export(result.Prospects, stream);
        stream.Position = 0;

        return Results.File(stream, "text/csv; charset=utf-8", FileName(saved, "csv"));
    }

    // The municipality list rarely changes, so keep it in memory for a day instead of asking
    // Brønnøysund every time. Throws SearchFailedException if Brønnøysund can't be reached.
    private static async Task<List<Municipality>> LoadMunicipalitiesAsync(ProspectSearchService service, IMemoryCache cache)
    {
        var municipalities = await cache.GetOrCreateAsync("municipalities", async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromHours(24);
            return await service.GetMunicipalitiesAsync();
        });

        return municipalities ?? new();
    }

    // E.g. "prospects-0301-2026-10-08-1430.xlsx": municipality number and when the search was started (UTC).
    private static string FileName(SavedSearch search, string extension)
    {
        return $"prospects-{search.MunicipalityNumber}-{search.CreatedAt:yyyy-MM-dd-HHmm}.{extension}";
    }
}
