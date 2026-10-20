using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using ProspectResearch.Core.Accounts;

namespace ProspectResearch.Tests.Accounts;

/// <summary>
/// Tests for our account rules in AccountsSetup: password length (no other password rules), passwords
/// stored only as hashes, and the lockout after 5 wrong passwords. These run straight on Identity's
/// UserManager, without invite codes (those are tested in AccountServiceTests).
/// </summary>
public class AccountRulesTests : IAsyncLifetime
{
    private TestDatabase _db = null!;

    public async ValueTask InitializeAsync()
    {
        _db = await TestDatabase.CreateAsync();
    }

    public async ValueTask DisposeAsync()
    {
        await _db.DisposeAsync();
    }

    private static AppUser NewUser()
    {
        return new AppUser { UserName = "kari@firma.no", Email = "kari@firma.no", Name = "Kari Nordmann" };
    }

    // ---- Passwords ----

    // Long beats complicated: any 10 characters will do, no digits, capitals or symbols required.
    [Theory]
    [InlineData("abcdefghij")]            // exactly 10 small letters
    [InlineData("correct horse battery")] // a passphrase with spaces
    [InlineData("æøåæøåæøåæ")]            // Norwegian letters
    public async Task Password_AnyTenCharacters_IsAccepted(string password)
    {
        await using var scope = _db.NewScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();

        var result = await users.CreateAsync(NewUser(), password);

        Assert.True(result.Succeeded);
    }

    [Fact]
    public async Task Password_NineCharacters_IsTooShort()
    {
        await using var scope = _db.NewScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();

        var result = await users.CreateAsync(NewUser(), "abcdefghi");

        Assert.False(result.Succeeded);
        // Only "too short": no complaints about missing digits, capitals or symbols.
        Assert.Equal(["PasswordTooShort"], result.Errors.Select(e => e.Code));
    }

    [Fact]
    public async Task Password_IsOnlyStoredAsAHash()
    {
        await using var scope = _db.NewScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        var user = NewUser();
        await users.CreateAsync(user, "correct horse battery");

        // The database only keeps a "hash": a scrambled fingerprint that can check a password,
        // but can't be turned back into it. So a stolen database doesn't reveal anyone's password.
        Assert.NotNull(user.PasswordHash);
        Assert.DoesNotContain("correct horse battery", user.PasswordHash);
        Assert.True(await users.CheckPasswordAsync(user, "correct horse battery"));
        Assert.False(await users.CheckPasswordAsync(user, "wrong password"));
    }

    // ---- Lockout ----

    [Fact]
    public async Task Lockout_FiveWrongPasswords_LockTheAccountFor15Minutes()
    {
        await using var scope = _db.NewScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        var user = NewUser();
        await users.CreateAsync(user, "correct horse battery");

        // AccessFailedAsync is what the login endpoint's SignInManager calls after each wrong password.
        for (var attempt = 1; attempt <= 4; attempt++)
        {
            await users.AccessFailedAsync(user);
        }
        Assert.False(await users.IsLockedOutAsync(user)); // 4 wrong: still open

        await users.AccessFailedAsync(user);
        Assert.True(await users.IsLockedOutAsync(user));  // the 5th locks it

        // Locked until about 15 minutes from now (InRange allows a little slack for the test's own time).
        var lockedUntil = await users.GetLockoutEndDateAsync(user);
        Assert.NotNull(lockedUntil);
        Assert.InRange(lockedUntil.Value, DateTimeOffset.UtcNow.AddMinutes(14), DateTimeOffset.UtcNow.AddMinutes(16));
    }
}
