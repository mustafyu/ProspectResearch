using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ProspectResearch.Core.Data;

namespace ProspectResearch.Core.Accounts;

/// <summary>
/// One place that sets up user accounts: the database, ASP.NET Core Identity and our rules.
/// The console app uses it now, and the web API will too (W2b), so both follow exactly the same rules.
/// </summary>
public static class AccountsSetup
{
    /// <summary>
    /// Registers the database, Identity's user handling (UserManager), AccountService and AccountAdminService.
    /// "this IServiceCollection services" makes it an extension method: call it as services.AddAccounts(...).
    /// </summary>
    public static IdentityBuilder AddAccounts(this IServiceCollection services, string? databasePath)
    {
        // A fresh ProspectDbContext for each request (web) or each "scope" (console). Identity needs this.
        services.AddDbContext<ProspectDbContext>(options =>
            options.UseSqlite(ProspectDbContext.ConnectionStringFor(databasePath)));

        // "Scoped" = one per request (web) or per scope (console), like the database context they use.
        services.AddScoped<AccountService>();
        services.AddScoped<AccountAdminService>();

        // AddIdentityCore: user accounts without the extras we don't need yet (like roles).
        // AddEntityFrameworkStores: keep the users in our ProspectDbContext.
        return services
            .AddIdentityCore<AppUser>(ConfigureIdentity)
            .AddEntityFrameworkStores<ProspectDbContext>();
    }

    private static void ConfigureIdentity(IdentityOptions options)
    {
        // Passwords: long beats complicated. At least 10 characters, but no forced symbols, digits or
        // capitals. That's modern security advice: such rules make passwords harder to remember, not safer.
        options.Password.RequiredLength = 10;
        options.Password.RequireDigit = false;
        options.Password.RequireLowercase = false;
        options.Password.RequireUppercase = false;
        options.Password.RequireNonAlphanumeric = false;

        // Every account has its own email address. It's also the user name you log in with.
        options.User.RequireUniqueEmail = true;

        // After 5 wrong passwords in a row, the account is locked for 15 minutes. That stops anyone
        // from trying thousands of passwords. (It takes effect with the login endpoint in W2b.)
        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
    }
}
