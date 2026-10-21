using System.Globalization;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using ProspectResearch.Core.Accounts;
using ProspectResearch.Core.AI;
using ProspectResearch.Core.History;
using ProspectResearch.Core.Search;
using ProspectResearch.Core.Usage;

namespace ProspectResearch.Tests.Usage;

/// <summary>
/// Tests for AiUsageService, the monthly AI search limit: which searches count, the limit itself,
/// admins without a limit, and where months start and end (midnight on the 1st, Norwegian time).
/// Each test gets its own empty test database.
/// </summary>
public class AiUsageServiceTests : IAsyncLifetime
{
    private TestDatabase _db = null!;
    private SearchHistory _history = null!;

    public async ValueTask InitializeAsync()
    {
        _db = await TestDatabase.CreateAsync();
        _history = new SearchHistory(_db.DatabasePath);
    }

    public async ValueTask DisposeAsync()
    {
        await _db.DisposeAsync();
    }

    // ---- Helpers ----

    // A pretend clock that always says the same time. ": TimeProvider" builds on .NET's clock class,
    // and "override" replaces its GetUtcNow with ours.
    private class FixedClock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    private async Task<AppUser> CreateUserAsync(string email, bool isAdmin = false)
    {
        await using var scope = _db.NewScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        var user = new AppUser { UserName = email, Email = email, Name = email, IsAdmin = isAdmin };
        Assert.True((await users.CreateAsync(user, "correct horse battery")).Succeeded);
        return user;
    }

    // Starts a search, like the API does. With a product description it's an AI search.
    private async Task<Guid> AddSearchAsync(AppUser owner, bool withAi = true)
    {
        var id = Guid.NewGuid();
        var options = new SearchOptions { MunicipalityNumber = "0301", ProductDescription = withAi ? "project software" : "" };
        await _history.AddAsync(id, owner.Id, options);
        return id;
    }

    // A finished result; "aiRan" says whether the AI step actually ran (and cost money).
    private static SearchResult Result(bool aiRan)
    {
        return new SearchResult { AiRanking = aiRan ? new AiRankingResult { EstimatedCostUsd = 0.0052m } : null };
    }

    private async Task<int> UsedAsync(AppUser user)
    {
        return (await new AiUsageService(_history, monthlyLimit: 100).GetUsageAsync(user)).Used;
    }

    private static DateTime Utc(string time)
    {
        return DateTime.Parse(time, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal);
    }

    // ---- What counts ----

    [Fact]
    public async Task Counts_AiSearchesWaitingRunningOrCompleted()
    {
        var kari = await CreateUserAsync("kari@firma.no");
        await AddSearchAsync(kari);                                   // waiting
        await _history.MarkRunningAsync(await AddSearchAsync(kari));  // running
        await _history.SaveResultAsync(await AddSearchAsync(kari), Result(aiRan: true));

        Assert.Equal(3, await UsedAsync(kari));
    }

    [Fact]
    public async Task DoesNotCount_SearchesWithoutAi()
    {
        var kari = await CreateUserAsync("kari@firma.no");
        await AddSearchAsync(kari, withAi: false);
        await _history.SaveResultAsync(await AddSearchAsync(kari, withAi: false), Result(aiRan: false));

        Assert.Equal(0, await UsedAsync(kari));
    }

    [Fact]
    public async Task DoesNotCount_FailedSearches_OrSearchesWhereTheAiDidntRun()
    {
        var kari = await CreateUserAsync("kari@firma.no");
        await _history.SaveFailureAsync(await AddSearchAsync(kari), "Couldn't reach Brønnøysund.");
        await _history.SaveResultAsync(await AddSearchAsync(kari), Result(aiRan: false)); // AI failed: signal ranking used

        Assert.Equal(0, await UsedAsync(kari));
    }

    [Fact]
    public async Task DoesNotCount_OtherUsersSearches()
    {
        var kari = await CreateUserAsync("kari@firma.no");
        var ola = await CreateUserAsync("ola@firma.no");
        await AddSearchAsync(ola);

        Assert.Equal(0, await UsedAsync(kari));
    }

    [Fact]
    public async Task DoesNotCount_LastMonthsSearches()
    {
        var kari = await CreateUserAsync("kari@firma.no");
        await AddSearchAsync(kari); // started now

        // 40 days from now is always in a later month, so today's search belongs to "last month" then.
        var nextMonth = new AiUsageService(_history, 100, new FixedClock(DateTimeOffset.UtcNow.AddDays(40)));

        Assert.Equal(0, (await nextMonth.GetUsageAsync(kari)).Used);
    }

    // ---- The limit ----

    [Fact]
    public async Task UnderTheLimit_CanStart_AtTheLimit_CanNot()
    {
        var kari = await CreateUserAsync("kari@firma.no");
        var service = new AiUsageService(_history, monthlyLimit: 2);

        await AddSearchAsync(kari);
        var afterOne = await service.GetUsageAsync(kari);
        await AddSearchAsync(kari);
        var afterTwo = await service.GetUsageAsync(kari);

        Assert.Equal(2, afterOne.Limit);
        Assert.True(afterOne.CanStartAiSearch);  // 1 of 2 used
        Assert.False(afterTwo.CanStartAiSearch); // 2 of 2 used
    }

    [Fact]
    public async Task Admins_HaveNoLimit()
    {
        var admin = await CreateUserAsync("admin@firma.no", isAdmin: true);
        await AddSearchAsync(admin);

        // Even with a limit of 0 for everyone else.
        var usage = await new AiUsageService(_history, monthlyLimit: 0).GetUsageAsync(admin);

        Assert.Null(usage.Limit);
        Assert.True(usage.CanStartAiSearch);
    }

    [Fact]
    public void NegativeLimit_IsAMistakeInTheSettings()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new AiUsageService(_history, monthlyLimit: -1));
    }

    // ---- Months follow Norwegian time ----
    // Norway is UTC+2 in summer time (until the last Sunday in October) and UTC+1 in winter.

    [Theory]
    [InlineData("2026-10-21T12:00:00Z", "2026-09-30T22:00:00Z")] // October started at 00:00 summer time
    [InlineData("2026-10-31T23:30:00Z", "2026-10-31T23:00:00Z")] // already 00:30 on 1 November in Norway
    [InlineData("2026-01-15T08:00:00Z", "2025-12-31T23:00:00Z")] // January started at 00:00 winter time
    public void MonthStart_IsMidnightOnTheFirst_InNorway(string now, string expectedStart)
    {
        Assert.Equal(Utc(expectedStart), AiUsageService.MonthStartUtc(Utc(now)));
    }

    [Theory]
    [InlineData("2026-10-21T12:00:00Z", "2026-10-31T23:00:00Z")] // 1 November, winter time again
    [InlineData("2026-12-10T09:00:00Z", "2026-12-31T23:00:00Z")] // into the next year
    public void NextMonthStart_IsWhenTheCountStartsAgain(string now, string expectedReset)
    {
        Assert.Equal(Utc(expectedReset), AiUsageService.NextMonthStartUtc(Utc(now)));
    }
}
