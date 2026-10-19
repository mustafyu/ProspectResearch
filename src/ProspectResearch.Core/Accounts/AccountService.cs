using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using ProspectResearch.Core.Data;

namespace ProspectResearch.Core.Accounts;

/// <summary>
/// The rules for creating a normal user account: sign-up is invite-only, so every new account
/// uses up one valid invite code.
/// Logging in and the login cookie are web-specific, so the web API handles those itself;
/// this class only decides who may create an account.
/// </summary>
public class AccountService
{
    private readonly UserManager<AppUser> _users;
    private readonly ProspectDbContext _db;

    public AccountService(UserManager<AppUser> users, ProspectDbContext db)
    {
        _users = users;
        _db = db;
    }

    /// <summary>
    /// Creates a user account with an invite code. The code must exist, be unused and not expired.
    /// On success the code is marked as used by the new user.
    /// </summary>
    public async Task<RegisterResult> RegisterAsync(string inviteCode, string email, string name, string password)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return RegisterResult.Failure(RegisterErrors.NameRequired);
        }

        // A transaction makes everything below all-or-nothing: if creating the user fails, the invite
        // isn't used up; and two people can't use the same code at the same moment.
        // (Returning early without CommitAsync undoes the transaction automatically.)
        await using var transaction = await _db.Database.BeginTransactionAsync();

        var code = NormalizeCode(inviteCode);
        var invite = await _db.InviteCodes.FirstOrDefaultAsync(i => i.Code == code);
        if (invite == null)
        {
            return RegisterResult.Failure(RegisterErrors.InvalidInvite);
        }
        if (invite.IsUsed)
        {
            return RegisterResult.Failure(RegisterErrors.InviteUsed);
        }
        if (invite.IsExpired)
        {
            return RegisterResult.Failure(RegisterErrors.InviteExpired);
        }

        // The email is also the user name. UserManager checks it, checks the password rules
        // (see AccountsSetup), hashes the password and saves the user.
        var user = new AppUser { UserName = email.Trim(), Email = email.Trim(), Name = name.Trim() };
        var created = await _users.CreateAsync(user, password);
        if (!created.Succeeded)
        {
            return RegisterResult.Failure(created.Errors.Select(e => e.Code));
        }

        invite.UsedAt = DateTime.UtcNow;
        invite.UsedByUserId = user.Id;
        await _db.SaveChangesAsync();
        await transaction.CommitAsync();

        return RegisterResult.Success(user);
    }

    /// <summary>
    /// Accepts codes the way people type them: "k7qm 4xpa 9trf" or "K7QM4XPA9TRF" become "K7QM-4XPA-9TRF".
    /// </summary>
    public static string NormalizeCode(string code)
    {
        // Keep only letters and digits, in capitals.
        var cleaned = new string(code.Where(char.IsLetterOrDigit).ToArray()).ToUpperInvariant();

        // Codes are 12 characters, shown in groups of 4. Anything else can't be a real code: leave it,
        // so it simply won't match.
        return cleaned.Length == 12 ? $"{cleaned[..4]}-{cleaned[4..8]}-{cleaned[8..]}" : cleaned;
    }
}
