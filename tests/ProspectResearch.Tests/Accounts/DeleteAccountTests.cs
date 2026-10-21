using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ProspectResearch.Core.Accounts;
using ProspectResearch.Core.Data;
using ProspectResearch.Core.History;
using ProspectResearch.Core.Search;

namespace ProspectResearch.Tests.Accounts;

/// <summary>
/// Tests for AccountService.DeleteAccountAsync (the "delete my account" button, GDPR): the user and all
/// their searches are gone, the invite code stays used but forgets who used it, and other users are untouched.
/// Each test gets its own empty test database.
/// </summary>
public class DeleteAccountTests : IAsyncLifetime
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

    // Signs up with a fresh invite code, like a real user. Returns the user's ID.
    private async Task<string> SignUpAsync(string email, string code)
    {
        await using var scope = _db.NewScope();
        var db = scope.ServiceProvider.GetRequiredService<ProspectDbContext>();
        db.InviteCodes.Add(new InviteCode { Code = code, ExpiresAt = DateTime.UtcNow.AddDays(7) });
        await db.SaveChangesAsync();

        var result = await scope.ServiceProvider.GetRequiredService<AccountService>()
            .RegisterAsync(code, email, "Test User", "correct horse battery");
        Assert.True(result.Succeeded);
        return result.User!.Id;
    }

    private async Task<Guid> AddSearchAsync(string ownerId)
    {
        var id = Guid.NewGuid();
        await _history.AddAsync(id, ownerId, new SearchOptions { MunicipalityNumber = "0301" });
        return id;
    }

    // Deletes the account in its own scope, like one request to the API.
    private async Task<List<string>> DeleteAsync(string userId)
    {
        await using var scope = _db.NewScope();
        var user = await scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>().FindByIdAsync(userId);
        return await scope.ServiceProvider.GetRequiredService<AccountService>().DeleteAccountAsync(user!);
    }

    private async Task<AppUser?> FindUserAsync(string userId)
    {
        await using var scope = _db.NewScope();
        return await scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>().FindByIdAsync(userId);
    }

    private async Task<InviteCode> FindInviteAsync(string code)
    {
        await using var scope = _db.NewScope();
        return await scope.ServiceProvider.GetRequiredService<ProspectDbContext>().InviteCodes.SingleAsync(i => i.Code == code);
    }

    // ---- Tests ----

    [Fact]
    public async Task Delete_RemovesTheUser_AndAllTheirSearches()
    {
        var kari = await SignUpAsync("kari@firma.no", "AAAA-AAAA-AAAA");
        var first = await AddSearchAsync(kari);
        var second = await AddSearchAsync(kari);

        var problems = await DeleteAsync(kari);

        Assert.Empty(problems);
        Assert.Null(await FindUserAsync(kari));
        Assert.Empty(await _history.ListOwnedAsync(kari));
        // Even with the ID, the searches can't be found any more: they're really gone, not just hidden.
        Assert.Null(await _history.GetOwnedAsync(first, kari));
        Assert.Null(await _history.GetOwnedAsync(second, kari));
    }

    [Fact]
    public async Task Delete_KeepsTheInviteUsed_ButForgetsWhoUsedIt()
    {
        var kari = await SignUpAsync("kari@firma.no", "AAAA-AAAA-AAAA");

        await DeleteAsync(kari);
        var invite = await FindInviteAsync("AAAA-AAAA-AAAA");

        Assert.True(invite.IsUsed);           // nobody can sign up with it again
        Assert.Null(invite.UsedByUserId);     // but it no longer points to the deleted user
    }

    [Fact]
    public async Task Delete_LeavesOtherUsersAlone()
    {
        var kari = await SignUpAsync("kari@firma.no", "AAAA-AAAA-AAAA");
        var ola = await SignUpAsync("ola@firma.no", "BBBB-BBBB-BBBB");
        var olasSearch = await AddSearchAsync(ola);

        await DeleteAsync(kari);

        Assert.NotNull(await FindUserAsync(ola));
        Assert.NotNull(await _history.GetOwnedAsync(olasSearch, ola));
        Assert.Equal(ola, (await FindInviteAsync("BBBB-BBBB-BBBB")).UsedByUserId);
    }

    [Fact]
    public async Task Delete_ThenSignUpAgain_WithANewInvite_Works()
    {
        // The email address is free again after deleting, so the person can come back later.
        var kari = await SignUpAsync("kari@firma.no", "AAAA-AAAA-AAAA");
        await DeleteAsync(kari);

        var again = await SignUpAsync("kari@firma.no", "CCCC-CCCC-CCCC");

        Assert.NotEqual(kari, again); // a brand-new account
    }
}
