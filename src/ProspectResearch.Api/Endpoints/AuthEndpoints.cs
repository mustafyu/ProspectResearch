using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using ProspectResearch.Api.Auth;
using ProspectResearch.Api.Contracts;
using ProspectResearch.Core.Accounts;

namespace ProspectResearch.Api.Endpoints;

/// <summary>
/// The login endpoints:
///   POST /api/auth/register   create an account with an invite code, and log in
///   POST /api/auth/login      log in with email and password
///   POST /api/auth/logout     log out
///   GET  /api/auth/me         who is logged in (401 if nobody)
/// Logging in sets a secure, HttpOnly cookie (see Auth/AuthSetup.cs); the browser then sends it with
/// every request by itself. Errors come back as "problem details" JSON with a "codes" list the website
/// translates, e.g. { "status": 400, "codes": ["inviteUsed"] }.
/// </summary>
public static class AuthEndpoints
{
    // Error codes for login (registration's codes are in Core: RegisterErrors and Identity's own).
    private const string InvalidCredentials = "invalidCredentials";
    private const string LockedOut = "lockedOut";

    public static void MapAuthEndpoints(this WebApplication app)
    {
        var auth = app.MapGroup("/api/auth");

        // Register and login count towards the rate limit (10 attempts a minute, see AuthSetup).
        auth.MapPost("/register", RegisterAsync).RequireRateLimiting(AuthSetup.LoginRateLimit);
        auth.MapPost("/login", LoginAsync).RequireRateLimiting(AuthSetup.LoginRateLimit);
        auth.MapPost("/logout", LogoutAsync);
        auth.MapGet("/me", GetMeAsync);
    }

    private static async Task<IResult> RegisterAsync(
        RegisterRequest request, AccountService accounts, SignInManager<AppUser> signIn)
    {
        // "?? ''" guards against a field missing from the JSON: AccountService then rejects it properly.
        var result = await accounts.RegisterAsync(
            request.InviteCode ?? "", request.Email ?? "", request.Name ?? "", request.Password ?? "");

        if (!result.Succeeded)
        {
            return Problem(StatusCodes.Status400BadRequest, "Registration failed.", result.ErrorCodes);
        }

        // Log the new user straight in. isPersistent: true keeps the cookie after the browser closes.
        await signIn.SignInAsync(result.User!, isPersistent: true);
        return Results.Ok(ToMe(result.User!));
    }

    private static async Task<IResult> LoginAsync(
        LoginRequest request, SignInManager<AppUser> signIn, UserManager<AppUser> users)
    {
        var email = (request.Email ?? "").Trim();

        // Checks the password against the stored hash. lockoutOnFailure: true counts wrong passwords,
        // and locks the account for 15 minutes after 5 in a row (see AccountsSetup).
        var result = await signIn.PasswordSignInAsync(email, request.Password ?? "", isPersistent: true, lockoutOnFailure: true);

        if (result.IsLockedOut)
        {
            return Problem(StatusCodes.Status403Forbidden, "Too many failed attempts. Try again later.", [LockedOut]);
        }
        if (!result.Succeeded)
        {
            // The same answer whether the email or the password was wrong, so nobody can use the login form
            // to find out which email addresses have an account.
            return Problem(StatusCodes.Status401Unauthorized, "Wrong email or password.", [InvalidCredentials]);
        }

        var user = await users.FindByNameAsync(email);
        return Results.Ok(ToMe(user!));
    }

    private static async Task<IResult> LogoutAsync(SignInManager<AppUser> signIn)
    {
        // Tells the browser to delete the login cookie. 204 = done, nothing to send back.
        await signIn.SignOutAsync();
        return Results.NoContent();
    }

    // ClaimsPrincipal is "whoever is calling", built from the login cookie by UseAuthentication().
    private static async Task<IResult> GetMeAsync(ClaimsPrincipal caller, UserManager<AppUser> users)
    {
        var user = await users.GetUserAsync(caller);
        return user == null ? Results.Unauthorized() : Results.Ok(ToMe(user));
    }

    private static MeResponse ToMe(AppUser user)
    {
        return new MeResponse(user.Email ?? "", user.Name, user.IsAdmin);
    }

    // An error answer in the standard "problem details" format, plus our "codes" list for the website.
    private static IResult Problem(int status, string title, IEnumerable<string> codes)
    {
        return Results.Problem(
            statusCode: status,
            title: title,
            extensions: new Dictionary<string, object?> { ["codes"] = codes.ToList() });
    }
}
