using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ProspectResearch.Core.Accounts;
using ProspectResearch.Core.AI;
using ProspectResearch.Core.History;
using ProspectResearch.Core.Models;
using ProspectResearch.Core.Search;

namespace ProspectResearch.Tests.History;

/// <summary>
/// Tests for SearchHistory: saving searches and their results, reading them back only for their owner,
/// the "My searches" list, and cleaning up after a restart. Each test gets its own empty test database.
/// </summary>
public class SearchHistoryTests : IAsyncLifetime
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

    // Searches must belong to a real user (the database checks that), so tests create users first.
    private async Task<string> CreateUserAsync(string email)
    {
        await using var scope = _db.NewScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        var user = new AppUser { UserName = email, Email = email, Name = email };
        Assert.True((await users.CreateAsync(user, "correct horse battery")).Succeeded);
        return user.Id;
    }

    // Saves a new search with a new ID, like the API does when someone starts one.
    private async Task<Guid> AddSearchAsync(string ownerId)
    {
        var id = Guid.NewGuid();
        await _history.AddAsync(id, ownerId, new SearchOptions { MunicipalityNumber = "0301" });
        return id;
    }

    // A small result with these companies, and an AI cost.
    private static SearchResult ResultWith(params string[] companyNames)
    {
        return new SearchResult
        {
            Prospects = companyNames.Select(name => new Prospect { Company = new Company { Name = name } }).ToList(),
            AiRanking = new AiRankingResult { Model = "claude-haiku-4-5", EstimatedCostUsd = 0.0052m },
        };
    }

    // ---- Saving and reading ----

    [Fact]
    public async Task Add_SavesWhatWasSearchedFor_AsQueued()
    {
        var kari = await CreateUserAsync("kari@firma.no");
        var id = Guid.NewGuid();
        var options = new SearchOptions
        {
            MunicipalityNumber = "4601",
            IndustryCodes = ["41", "42"],
            MinEmployees = 20,
            MaxEmployees = 199,
            MaxResults = 5,
            ProductDescription = "project-management software",
            Language = "no",
        };

        await _history.AddAsync(id, kari, options);
        var saved = await _history.GetOwnedAsync(id, kari);

        Assert.NotNull(saved);
        Assert.Equal(SearchStatus.Queued, saved.Status);
        Assert.Equal("4601", saved.MunicipalityNumber);
        Assert.Equal(["41", "42"], saved.IndustryCodes);
        Assert.Equal(20, saved.MinEmployees);
        Assert.Equal(199, saved.MaxEmployees);
        Assert.Equal(5, saved.MaxResults);
        Assert.Equal("project-management software", saved.ProductDescription);
        Assert.Equal("no", saved.Language);
        Assert.Null(saved.ReadResult()); // no result yet
    }

    [Fact]
    public async Task Add_UnknownUser_IsRefusedByTheDatabase()
    {
        // The foreign key: a search can't belong to a user that doesn't exist.
        await Assert.ThrowsAsync<DbUpdateException>(() => AddSearchAsync("no-such-user"));
    }

    [Fact]
    public async Task GetOwned_OnlyTheOwnerCanReadIt()
    {
        var kari = await CreateUserAsync("kari@firma.no");
        var ola = await CreateUserAsync("ola@firma.no");
        var id = await AddSearchAsync(kari);

        Assert.NotNull(await _history.GetOwnedAsync(id, kari));
        Assert.Null(await _history.GetOwnedAsync(id, ola));             // someone else's search
        Assert.Null(await _history.GetOwnedAsync(id, null));            // not logged in
        Assert.Null(await _history.GetOwnedAsync(Guid.NewGuid(), kari)); // a search that doesn't exist
    }

    [Fact]
    public async Task SaveResult_CompletesTheSearch_AndKeepsTheResult()
    {
        var kari = await CreateUserAsync("kari@firma.no");
        var id = await AddSearchAsync(kari);

        await _history.MarkRunningAsync(id);
        Assert.Equal(SearchStatus.Running, (await _history.GetOwnedAsync(id, kari))!.Status);

        await _history.SaveResultAsync(id, ResultWith("Bygg AS", "Maler AS"));
        var saved = await _history.GetOwnedAsync(id, kari);

        Assert.Equal(SearchStatus.Completed, saved!.Status);
        Assert.NotNull(saved.FinishedAt);
        Assert.Equal(2, saved.ProspectCount);
        Assert.Equal(0.0052m, saved.AiCostUsd);
        Assert.Equal(["Bygg AS", "Maler AS"], saved.ReadResult()!.Prospects.Select(p => p.Company.Name));
    }

    [Fact]
    public async Task SaveFailure_KeepsTheMessageForTheUser()
    {
        var kari = await CreateUserAsync("kari@firma.no");
        var id = await AddSearchAsync(kari);

        await _history.SaveFailureAsync(id, "Couldn't reach Brønnøysund.");
        var saved = await _history.GetOwnedAsync(id, kari);

        Assert.Equal(SearchStatus.Failed, saved!.Status);
        Assert.Equal("Couldn't reach Brønnøysund.", saved.Error);
        Assert.NotNull(saved.FinishedAt);
    }

    [Fact]
    public async Task Update_SearchThatIsntSaved_FailsLoudly()
    {
        await Assert.ThrowsAsync<InvalidOperationException>(() => _history.SaveFailureAsync(Guid.NewGuid(), "x"));
    }

    [Fact]
    public async Task Times_ComeBackAsUtc()
    {
        var kari = await CreateUserAsync("kari@firma.no");
        var id = await AddSearchAsync(kari);
        await _history.SaveFailureAsync(id, "x");

        var saved = await _history.GetOwnedAsync(id, kari);

        // Without the UTC fix in ProspectDbContext these would be "Unspecified", and the website would be hours off.
        Assert.Equal(DateTimeKind.Utc, saved!.CreatedAt.Kind);
        Assert.Equal(DateTimeKind.Utc, saved.FinishedAt!.Value.Kind);
    }

    // ---- My searches ----

    [Fact]
    public async Task ListOwned_OnlyMySearches_NewestFirst()
    {
        var kari = await CreateUserAsync("kari@firma.no");
        var ola = await CreateUserAsync("ola@firma.no");
        var first = await AddSearchAsync(kari);
        var second = await AddSearchAsync(kari);
        await AddSearchAsync(ola);
        var third = await AddSearchAsync(kari);

        var list = await _history.ListOwnedAsync(kari);

        Assert.Equal([third, second, first], list.Select(s => s.Id));
    }

    [Fact]
    public async Task ListOwned_ShowsStatusAndCompanyCount()
    {
        var kari = await CreateUserAsync("kari@firma.no");
        var id = await AddSearchAsync(kari);
        await _history.SaveResultAsync(id, ResultWith("Bygg AS", "Maler AS", "Rør AS"));

        var row = Assert.Single(await _history.ListOwnedAsync(kari));

        Assert.Equal(SearchStatus.Completed, row.Status);
        Assert.Equal(3, row.ProspectCount);
        Assert.Equal("0301", row.MunicipalityNumber);
    }

    // ---- After a restart, and deleting users ----

    [Fact]
    public async Task MarkInterrupted_FailsOnlyUnfinishedSearches()
    {
        var kari = await CreateUserAsync("kari@firma.no");
        var queued = await AddSearchAsync(kari);
        var running = await AddSearchAsync(kari);
        var completed = await AddSearchAsync(kari);
        await _history.MarkRunningAsync(running);
        await _history.SaveResultAsync(completed, ResultWith("Bygg AS"));

        var marked = await _history.MarkInterruptedAsync();

        Assert.Equal(2, marked);
        foreach (var id in new[] { queued, running })
        {
            var search = await _history.GetOwnedAsync(id, kari);
            Assert.Equal(SearchStatus.Failed, search!.Status);
            Assert.Contains("restarted", search.Error);
        }
        Assert.Equal(SearchStatus.Completed, (await _history.GetOwnedAsync(completed, kari))!.Status);
    }

    [Fact]
    public async Task DeletingAUser_DeletesTheirSearches()
    {
        var kari = await CreateUserAsync("kari@firma.no");
        var id = await AddSearchAsync(kari);

        await using (var scope = _db.NewScope())
        {
            var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
            await users.DeleteAsync((await users.FindByIdAsync(kari))!);
        }

        // Cascade delete (GDPR): the database removed the search together with the user.
        // (If the row were still there, it would still have Kari's ID as owner, and be found.)
        Assert.Null(await _history.GetOwnedAsync(id, kari));
    }
}
