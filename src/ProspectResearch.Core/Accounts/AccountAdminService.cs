using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using ProspectResearch.Core.Data;

namespace ProspectResearch.Core.Accounts;

/// <summary>
/// What an admin can do with accounts: create the first admin, create invite codes, and list them.
/// Used by the console app's admin commands now, and by the admin page later (W6).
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

    /// <summary>All invite codes, newest first.</summary>
    public async Task<List<InviteCode>> ListInvitesAsync()
    {
        return await _db.InviteCodes
            .AsNoTracking()
            .OrderByDescending(i => i.CreatedAt)
            .ToListAsync();
    }
}
