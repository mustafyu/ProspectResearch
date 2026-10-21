using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using ProspectResearch.Core.Data;

namespace ProspectResearch.Core.Accounts;

/// <summary>
/// What an admin can do with accounts: create the first admin, create invite codes and list them,
/// and give a user a new password. Used by the console app's admin commands now, and by the admin page later.
/// </summary>
public class AccountAdminService
{
    // UserManager is Identity's helper for users: it checks the password rules, hashes the password
    // (so the real password is never stored) and saves the user.
    private readonly UserManager<AppUser> _users;
    private readonly ProspectDbContext _db;

    public AccountAdminService(UserManager<AppUser> users, ProspectDbContext db)
    {
        _users = users;
        _db = db;
    }

    /// <summary>
    /// Creates an admin account. Returns what's wrong (e.g. "Passwords must be at least 10 characters."),
    /// or an empty list if it worked.
    /// </summary>
    public async Task<List<string>> CreateAdminAsync(string email, string name, string password)
    {
        var user = new AppUser { UserName = email, Email = email, Name = name, IsAdmin = true };

        // IdentityResult says whether it worked, and if not, why (one message per problem).
        var result = await _users.CreateAsync(user, password);
        return result.Succeeded ? new List<string>() : result.Errors.Select(e => e.Description).ToList();
    }

    /// <summary>
    /// Creates a new invite code that works for the given number of days.
    /// </summary>
    public async Task<InviteCode> CreateInviteAsync(string note, int validDays)
    {
        var invite = new InviteCode
        {
            Code = InviteCode.GenerateCode(),
            Note = note,
            ExpiresAt = DateTime.UtcNow.AddDays(validDays),
        };

        _db.InviteCodes.Add(invite);
        await _db.SaveChangesAsync();
        return invite;
    }

    /// <summary>
    /// Gives a user a new password, for someone who forgot theirs (there's no "reset by email" yet).
    /// Also unlocks the account, in case they locked it trying to remember. Logs the user out everywhere.
    /// Returns what's wrong (e.g. "Passwords must be at least 10 characters."), or an empty list if it worked.
    /// </summary>
    public async Task<List<string>> ResetPasswordAsync(string email, string newPassword)
    {
        var user = await _users.FindByEmailAsync(email.Trim());
        if (user == null)
        {
            return new List<string> { $"There's no account with the email {email.Trim()}." };
        }

        // Check the new password against our rules first, so a bad one never leaves the user without a password.
        var problems = new List<string>();
        foreach (var validator in _users.PasswordValidators)
        {
            var check = await validator.ValidateAsync(_users, user, newPassword);
            problems.AddRange(check.Errors.Select(e => e.Description));
        }
        if (problems.Count > 0)
        {
            return problems;
        }

        // All or nothing: the old password is only removed if the new one is saved too.
        await using var transaction = await _db.Database.BeginTransactionAsync();

        // Without email there's no reset link, so: remove the old password and set the new one.
        // RemovePasswordAsync also changes the user's "security stamp", which logs them out everywhere.
        var removed = await _users.RemovePasswordAsync(user);
        var added = removed.Succeeded ? await _users.AddPasswordAsync(user, newPassword) : removed;
        if (!added.Succeeded)
        {
            return added.Errors.Select(e => e.Description).ToList();
        }

        // Unlock the account and start counting wrong passwords from zero again.
        await _users.SetLockoutEndDateAsync(user, null);
        await _users.ResetAccessFailedCountAsync(user);

        await transaction.CommitAsync();
        return new List<string>();
    }

    /// <summary>All invite codes, newest first.</summary>
    public async Task<List<InviteCode>> ListInvitesAsync()
    {
        return await _db.InviteCodes
            .AsNoTracking()
            .OrderByDescending(i => i.CreatedAt)
            .ToListAsync();
    }
}
