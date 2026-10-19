using Microsoft.AspNetCore.Identity;

namespace ProspectResearch.Core.Accounts;

/// <summary>
/// A user of the website (a salesperson, or an admin).
/// ": IdentityUser" gives us everything ASP.NET Core Identity needs for free: Id, Email, UserName,
/// a safely hashed password (never the password itself), failed-login counting and lockout.
/// We only add our own extra fields below.
/// </summary>
public class AppUser : IdentityUser
{
    // The name shown in the app, e.g. "Kari Nordmann".
    public string Name { get; set; } = "";

    // Admins can create invite codes and (later, in W6) see users and usage.
    public bool IsAdmin { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
