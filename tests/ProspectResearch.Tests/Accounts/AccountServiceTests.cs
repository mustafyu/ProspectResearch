using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ProspectResearch.Core.Accounts;
using ProspectResearch.Core.Data;

namespace ProspectResearch.Tests.Accounts;

/// <summary>
/// Tests for AccountService.RegisterAsync, the sign-up rules: an account needs a valid, unused,
/// unexpired invite code, and a failed sign-up must not use up the code.
/// Each test gets its own empty test database (see TestDatabase).
/// </summary>
// IAsyncLifetime: xUnit calls InitializeAsync before each test and DisposeAsync after it.
public class AccountServiceTests : IAsyncLifetime
{
    private const string Code = "K7QM-4XPA-9TRF";
    private const string GoodPassword = "correct horse battery";

    // "null!" tells C# "this isn't null when it's used": InitializeAsync sets it before every test.
    private TestDatabase _db = null!;

    public async ValueTask InitializeAsync()
    {
        _db = await TestDatabase.CreateAsync();
    }

    public async ValueTask DisposeAsync()
    {
        await _db.DisposeAsync();
    }

    // ---- Helpers ----
    // The "= ..." parameters have defaults, so a test only passes what it's about,
    // e.g. RegisterAsync(password: "short") keeps the default code, email and name.

    // Puts an invite in the database. By default it's unused and valid for another week.
    private async Task AddInviteAsync(string code = Code, DateTime? expiresAt = null, DateTime? usedAt = null)
    {
        await using var scope = _db.NewScope();
        var db = scope.ServiceProvider.GetRequiredService<ProspectDbContext>();
        db.InviteCodes.Add(new InviteCode { Code = code, ExpiresAt = expiresAt ?? DateTime.UtcNow.AddDays(7), UsedAt = usedAt });
        await db.SaveChangesAsync();
    }

    // Signs up in its own scope, like one request to the API's register endpoint.
    private async Task<RegisterResult> RegisterAsync(
        string code = Code, string email = "kari@firma.no", string name = "Kari Nordmann", string password = GoodPassword)
    {
        await using var scope = _db.NewScope();
        return await scope.ServiceProvider.GetRequiredService<AccountService>().RegisterAsync(code, email, name, password);
    }

    // Reads the invite from the database in a new scope, to see what was really saved.
    private async Task<InviteCode> FindInviteAsync(string code = Code)
    {
        await using var scope = _db.NewScope();
        return await scope.ServiceProvider.GetRequiredService<ProspectDbContext>().InviteCodes.SingleAsync(i => i.Code == code);
    }

    // ---- Signing up ----

    [Fact]
    public async Task Register_ValidInvite_CreatesTheUser_AndUsesUpTheInvite()
    {
        await AddInviteAsync();

        var result = await RegisterAsync();

        Assert.True(result.Succeeded);
        Assert.Empty(result.ErrorCodes);
        Assert.Equal("kari@firma.no", result.User!.Email);
        Assert.Equal("Kari Nordmann", result.User.Name);

        var invite = await FindInviteAsync();
        Assert.True(invite.IsUsed);
        Assert.Equal(result.User.Id, invite.UsedByUserId); // we can see who used it
    }

    [Fact]
    public async Task Register_TrimsSpacesAroundEmailAndName()
    {
        await AddInviteAsync();

        var result = await RegisterAsync(email: "  kari@firma.no ", name: "  Kari Nordmann  ");

        Assert.Equal("kari@firma.no", result.User!.Email);
        Assert.Equal("Kari Nordmann", result.User.Name);
    }

    [Fact]
    public async Task Register_CodeTypedLoosely_StillWorks()
    {
        await AddInviteAsync();

        var result = await RegisterAsync(code: "k7qm 4xpa 9trf");

        Assert.True(result.Succeeded);
    }

    // ---- Bad invite codes ----

    [Fact]
    public async Task Register_UnknownCode_Fails()
    {
        await AddInviteAsync();

        var result = await RegisterAsync(code: "AAAA-BBBB-CCCC");

        Assert.False(result.Succeeded);
        Assert.Equal([RegisterErrors.InvalidInvite], result.ErrorCodes);
    }

    [Fact]
    public async Task Register_UsedCode_Fails()
    {
        await AddInviteAsync(usedAt: DateTime.UtcNow.AddDays(-1));

        var result = await RegisterAsync();

        Assert.Equal([RegisterErrors.InviteUsed], result.ErrorCodes);
    }

    [Fact]
    public async Task Register_ExpiredCode_Fails()
    {
        await AddInviteAsync(expiresAt: DateTime.UtcNow.AddMinutes(-1));

        var result = await RegisterAsync();

        Assert.Equal([RegisterErrors.InviteExpired], result.ErrorCodes);
    }

    [Fact]
    public async Task Register_SameCodeTwice_SecondOneFails()
    {
        await AddInviteAsync();
        await RegisterAsync(email: "kari@firma.no");

        var second = await RegisterAsync(email: "ola@firma.no");

        Assert.Equal([RegisterErrors.InviteUsed], second.ErrorCodes);
    }

    // ---- Bad details: the sign-up fails, and the invite can still be used ----

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Register_NoName_Fails_AndKeepsTheInvite(string name)
    {
        await AddInviteAsync();

        var result = await RegisterAsync(name: name);

        Assert.Equal([RegisterErrors.NameRequired], result.ErrorCodes);
        Assert.False((await FindInviteAsync()).IsUsed);
    }

    [Fact]
    public async Task Register_TooLongName_Fails_AndKeepsTheInvite()
    {
        await AddInviteAsync();

        var result = await RegisterAsync(name: new string('N', AccountService.MaxNameLength + 1));

        Assert.Equal([RegisterErrors.NameTooLong], result.ErrorCodes);
        Assert.False((await FindInviteAsync()).IsUsed);
    }

    [Fact]
    public async Task Register_TooLongEmail_Fails()
    {
        await AddInviteAsync();

        var result = await RegisterAsync(email: new string('a', AccountService.MaxEmailLength) + "@firma.no");

        Assert.Equal([RegisterErrors.EmailTooLong], result.ErrorCodes);
    }

    [Fact]
    public async Task Register_ShortPassword_Fails_AndKeepsTheInvite()
    {
        await AddInviteAsync();

        var result = await RegisterAsync(password: "123456789"); // 9 characters, 10 needed

        // "PasswordTooShort" is Identity's own code; the website translates it.
        Assert.Contains("PasswordTooShort", result.ErrorCodes);
        // The transaction in RegisterAsync undid everything, so the person can try again with the same code.
        Assert.False((await FindInviteAsync()).IsUsed);
    }

    [Fact]
    public async Task Register_InvalidEmail_Fails()
    {
        await AddInviteAsync();

        var result = await RegisterAsync(email: "not-an-email");

        Assert.Contains("InvalidEmail", result.ErrorCodes);
    }

    [Fact]
    public async Task Register_EmailTaken_Fails_EvenWithOtherCapitals_AndKeepsTheInvite()
    {
        await AddInviteAsync(code: "AAAA-AAAA-AAAA");
        await AddInviteAsync(code: "BBBB-BBBB-BBBB");
        await RegisterAsync(code: "AAAA-AAAA-AAAA", email: "kari@firma.no");

        var result = await RegisterAsync(code: "BBBB-BBBB-BBBB", email: "KARI@firma.no");

        Assert.Contains("DuplicateEmail", result.ErrorCodes);
        Assert.False((await FindInviteAsync("BBBB-BBBB-BBBB")).IsUsed);
    }
}
