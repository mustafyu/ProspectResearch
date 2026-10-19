using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Caching.Memory;
using ProspectResearch.Api.Contracts;
using ProspectResearch.Api.Searches;
using ProspectResearch.Core.Accounts;
using ProspectResearch.Core.Export;
using ProspectResearch.Core.Search;

namespace ProspectResearch.Api.Endpoints;

/// <summary>
/// All the API's addresses ("endpoints") and what each one does:
///   GET  /api/municipalities          all municipalities, for the search form
///   POST /api/searches                start a search (it runs in the background), returns its ID
///   GET  /api/searches/{id}           progress, and the results once it's done
///   GET  /api/searches/{id}/excel     the results as an Excel file
///   GET  /api/searches/{id}/csv       the results as a CSV file
/// The /api/searches endpoints need a logged-in user (401 otherwise), and each user only sees their own
/// searches: someone else's search answers 404, exactly like one that doesn't exist.
/// </summary>
public static class ProspectEndpoints
{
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
        searches.MapPost("/", StartSearch);
        // "{id:guid}" means this part of the address is the search ID, and it must look like a Guid.
        searches.MapGet("/{id:guid}", GetSearch);
        searches.MapGet("/{id:guid}/excel", DownloadExcel);
        searches.MapGet("/{id:guid}/csv", DownloadCsv);
    }

    // ASP.NET Core fills in the parameters itself: services it knows (like ProspectSearchService),
    // values from the address (like id) and the JSON body (like StartSearchRequest).
    // IResult is "an HTTP answer": Results.Ok(...) = 200 with JSON, Results.NotFound() = 404, and so on.

    private static async Task<IResult> GetMunicipalitiesAsync(ProspectSearchService service, IMemoryCache cache)
    {
        try
        {
            // The list rarely changes, so keep it in memory for a day instead of asking Brønnøysund every time.
            var municipalities = await cache.GetOrCreateAsync("municipalities", async entry =>
            {
                entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromHours(24);
                return await service.GetMunicipalitiesAsync();
            });

            var result = (municipalities ?? new())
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

    // ClaimsPrincipal "caller" is whoever is calling, built from the login cookie.
    // UserManager.GetUserId reads their user ID from it. (RequireAuthorization above guarantees someone is logged in.)
    private static IResult StartSearch(
        StartSearchRequest request, ClaimsPrincipal caller, UserManager<AppUser> users, SearchJobStore store, SearchQueue queue)
    {
        var options = new SearchOptions
        {
            MunicipalityNumber = request.MunicipalityNumber ?? "",
            MinEmployees = request.MinEmployees,
            MaxResults = request.MaxResults,
            ProductDescription = request.ProductDescription ?? "",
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

        // The search belongs to whoever started it.
        var job = new SearchJob(options, users.GetUserId(caller)!);
        store.Add(job);
        queue.Enqueue(job);

        // 202 = "accepted": the work has started but isn't finished. The address says where to follow it.
        return Results.Accepted($"/api/searches/{job.Id}", new StartSearchResponse(job.Id));
    }

    private static IResult GetSearch(Guid id, ClaimsPrincipal caller, UserManager<AppUser> users, SearchJobStore store)
    {
        // Only the caller's own search: someone else's gives 404, like a search that doesn't exist.
        var job = store.GetOwnedBy(id, users.GetUserId(caller));
        if (job == null)
        {
            return Results.NotFound();
        }

        var progress = new ProgressDto(job.Progress.Step, job.Progress.Stage, job.Progress.Done, job.Progress.Total);
        var result = job.Result == null ? null : ContractMapper.ToDto(job.Result);

        // ToString() gives "Completed"; ToLowerInvariant() makes it "completed" for the JSON.
        var response = new SearchStatusResponse(job.Id, job.Status.ToString().ToLowerInvariant(), progress, job.Error, result);
        return Results.Ok(response);
    }

    private static IResult DownloadExcel(Guid id, ClaimsPrincipal caller, UserManager<AppUser> users, SearchJobStore store)
    {
        var job = store.GetOwnedBy(id, users.GetUserId(caller));
        if (job?.Result == null)
        {
            return Results.NotFound();
        }

        // Build the file in memory, then send it. "Position = 0" rewinds to the start before sending.
        var stream = new MemoryStream();
        ExcelExporter.Export(job.Result.Prospects, stream);
        stream.Position = 0;

        // The content type tells the browser what kind of file it is.
        const string excelType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
        return Results.File(stream, excelType, FileName(job, "xlsx"));
    }

    private static IResult DownloadCsv(Guid id, ClaimsPrincipal caller, UserManager<AppUser> users, SearchJobStore store)
    {
        var job = store.GetOwnedBy(id, users.GetUserId(caller));
        if (job?.Result == null)
        {
            return Results.NotFound();
        }

        var stream = new MemoryStream();
        CsvExporter.Export(job.Result.Prospects, stream);
        stream.Position = 0;

        return Results.File(stream, "text/csv; charset=utf-8", FileName(job, "csv"));
    }

    // E.g. "prospects-0301-2026-10-08-1430.xlsx": municipality number and when the search was started.
    private static string FileName(SearchJob job, string extension)
    {
        return $"prospects-{job.Options.MunicipalityNumber}-{job.CreatedAt:yyyy-MM-dd-HHmm}.{extension}";
    }
}
