using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Identity;
using ProspectResearch.Core.Accounts;

namespace ProspectResearch.Api.Auth;

/// <summary>
/// Sets up logging in for the API: user accounts (from Core), a secure login cookie, and a limit on
/// how often someone can try to log in or register. Program.cs calls AddCookieLogin once at startup.
/// </summary>
public static class AuthSetup
{
    // The name of the rate-limit rule for login and register (used in AuthEndpoints).
    public const string LoginRateLimit = "login";

    // The name of the login cookie in the browser.
    private const string CookieName = "ProspectResearch.Auth";

    /// <summary>
    /// Registers accounts, Identity's sign-in handling, cookie authentication and the login rate limit.
    /// </summary>
    public static void AddCookieLogin(this WebApplicationBuilder builder, string? databasePath)
    {
        // Accounts from Core (database + Identity + our password rules), plus SignInManager, Identity's
        // helper that checks a password and creates the login cookie.
        builder.Services.AddAccounts(databasePath).AddSignInManager();

        // "Authentication" = finding out who is calling. Identity's cookie scheme reads the login cookie
        // on every request and turns it back into the logged-in user.
        builder.Services
            .AddAuthentication(IdentityConstants.ApplicationScheme)
            .AddIdentityCookies();

        builder.Services.ConfigureApplicationCookie(cookie =>
        {
            cookie.Cookie.Name = CookieName;
            cookie.Cookie.HttpOnly = true;               // JavaScript can't read it, so a bad script can't steal it
            cookie.Cookie.SameSite = SameSiteMode.Lax;   // not sent along when another website submits a form to us
            cookie.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
                ? CookieSecurePolicy.SameAsRequest       // local development runs on plain http
                : CookieSecurePolicy.Always;             // on a real server: only ever sent over https

            // Stay logged in for 14 days; every visit pushes that forward ("sliding").
            cookie.ExpireTimeSpan = TimeSpan.FromDays(14);
            cookie.SlidingExpiration = true;

            // By default ASP.NET Core sends you to a login *page*. An API should answer with a status code
            // instead, and let the website decide what to show: 401 = not logged in, 403 = not allowed.
            cookie.Events.OnRedirectToLogin = context =>
            {
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                return Task.CompletedTask;
            };
            cookie.Events.OnRedirectToAccessDenied = context =>
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                return Task.CompletedTask;
            };
        });

        // "Authorization" = deciding what a known user may do (e.g. "must be logged in" in W2c).
        builder.Services.AddAuthorization();

        // At most 10 login/register attempts per minute from the same address. Together with the account
        // lockout (5 wrong passwords, see AccountsSetup) this stops password-guessing scripts.
        // Note: behind a proxy (like the website forwarding /api in production) every request seems to come
        // from the proxy's address. Before launch, set up "forwarded headers" so the real address is used.
        builder.Services.AddRateLimiter(limiter =>
        {
            limiter.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            limiter.AddPolicy(LoginRateLimit, httpContext =>
                RateLimitPartition.GetFixedWindowLimiter(
                    partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                    factory: _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = 10,
                        Window = TimeSpan.FromMinutes(1),
                    }));
        });
    }
}
