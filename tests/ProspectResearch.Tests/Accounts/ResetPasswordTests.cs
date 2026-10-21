using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using ProspectResearch.Core.Accounts;

namespace ProspectResearch.Tests.Accounts;

/// <summary>
/// Tests for AccountAdminService.ResetPasswordAsync (the console's "reset-password" command, for users
/// who forgot their password): the new password works and the old one doesn't, a bad new password changes
/// nothing, and a locked account is unlocked. Each test gets its own empty test database.
/// </summary>
public class ResetPasswordTests : IAsyncLifetime
{
    private const string Email = "kari@firma.no";
    private const string OldPassword = "correct horse battery";
    private const string NewPassword = "a brand new passphrase";

    private TestDatabase _db = null!;

    public async ValueTask InitializeAsync()
    {
        _db = await TestDatabase.CreateAsync();

        await using var scope = _db.NewScope();
        var user = new AppUser { UserName = Email, Email = Email, Name = "Kari Nordmann" };
        await scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>().CreateAsync(user, OldPassword);
    }

    public async ValueTask DisposeAsync()
    {
        await _db.DisposeAsync();
    }

    // Resets in its own scope, like one run of the console command.
    private async Task<List<string>> ResetAsync(string email, string newPassword)
    {
        await using var scope = _db.NewScope();
        return await scope.ServiceProvider.GetRequiredService<AccountAdminService>().ResetPasswordAsync(email, newPassword);
    }

    // Checks a password against what's saved now (a new scope reads it fresh from the database).
    private async Task<bool> PasswordWorksAsync(string password)
    {
        await using var scope = _db.NewScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        return await users.CheckPasswordAsync((await users.FindByEmailAsync(Email))!, password);
    }

    [Fact]
    public async Task Reset_NewPasswordWorks_OldOneDoesnt()
    {
        var problems = await ResetAsync(Email, NewPassword);

        Assert.Empty(problems);
        Assert.True(await PasswordWorksAsync(NewPassword));
        Assert.False(await PasswordWorksAsync(OldPassword));
    }

    [Fact]
    public async Task Reset_TooShortPassword_ChangesNothing()
    {
        var problems = await ResetAsync(Email, "short");

        Assert.NotEmpty(problems);
        // The old password still works: a bad new one never leaves the account without a password.
        Assert.True(await PasswordWorksAsync(OldPassword));
    }

    [Fact]
    public async Task Reset_UnknownEmail_SaysSo()
    {
        var problems = await ResetAsync("nobody@firma.no", NewPassword);

        Assert.Contains("nobody@firma.no", Assert.Single(problems));
    }

    [Fact]
    public async Task Reset_UnlocksALockedAccount()
    {
        // Lock the account: 5 wrong passwords (what the login endpoint counts).
        await using (var scope = _db.NewScope())
        {
            var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
            var user = (await users.FindByEmailAsync(Email))!;
            for (var attempt = 0; attempt < 5; attempt++)
            {
                await users.AccessFailedAsync(user);
            }
            Assert.True(await users.IsLockedOutAsync(user));
        }

        await ResetAsync(Email, NewPassword);

        await using var check = _db.NewScope();
        var checkUsers = check.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        Assert.False(await checkUsers.IsLockedOutAsync((await checkUsers.FindByEmailAsync(Email))!));
    }
}
