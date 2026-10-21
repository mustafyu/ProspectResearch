using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using ProspectResearch.Api.Auth;
using ProspectResearch.Api.Contracts;
using ProspectResearch.Core.Accounts;

namespace ProspectResearch.Api.Endpoints;

/// <summary>
/// The endpoints for the settings page. Both need a logged-in user (401 otherwise):
///   POST /api/account/password   change my password (current password + new password)
///   POST /api/account/delete     delete my account and all my searches (confirm with my password)
/// Both check a password, so they count towards the same rate limit as logging in (see AuthSetup).
/// Errors come back as problem details with a "codes" list, e.g. ["PasswordMismatch"] for a wrong password.
/// </summary>
public static class AccountEndpoints
{
    // Identity's own code for "that's not the user's password". We use it for both endpoints,
    // so the website needs only one "wrong password" text.
    private const string WrongPassword = "PasswordMismatch";

    public static void MapAccountEndpoints(this WebApplication app)
    {
        var account = app.MapGroup("/api/account").RequireAuthorization();

        account.MapPost("/password", ChangePasswordAsync).RequireRateLimiting(AuthSetup.LoginRateLimit);
        account.MapPost("/delete", DeleteAccountAsync).RequireRateLimiting(AuthSetup.LoginRateLimit);
    }

    private static async Task<IResult> ChangePasswordAsync(
        ChangePasswordRequest request, ClaimsPrincipal caller, UserManager<AppUser> users, SignInManager<AppUser> signIn)
    {
        // GetUserAsync loads the logged-in user from the database (null if the account no longer exists).
        var user = await users.GetUserAsync(caller);
        if (user == null)
        {
            return Results.Unauthorized();
        }

        // Checks the current password, checks the new one against our rules (at least 10 characters),
        // and saves its hash.
        var result = await users.ChangePasswordAsync(user, request.CurrentPassword ?? "", request.NewPassword ?? "");
        if (!result.Succeeded)
        {
            // E.g. "PasswordMismatch" (wrong current password) or "PasswordTooShort" (new one too short).
            return ProblemResults.WithCodes(
                StatusCodes.Status400BadRequest, "The password wasn't changed.", result.Errors.Select(e => e.Code));
        }

        // A new password logs the account out everywhere else (Identity notices within about 30 minutes).
        // This gives the current browser a fresh login cookie, so it stays logged in.
        await signIn.RefreshSignInAsync(user);
        return Results.NoContent(); // 204 = done, nothing to send back
    }

    private static async Task<IResult> DeleteAccountAsync(
        DeleteAccountRequest request,
        ClaimsPrincipal caller,
        UserManager<AppUser> users,
        SignInManager<AppUser> signIn,
        AccountService accounts,
        ILogger<AccountService> logger)
    {
        var user = await users.GetUserAsync(caller);
        if (user == null)
        {
            return Results.Unauthorized();
        }

        // Ask for the password again, so nobody can delete the account from a computer that was left logged in.
        if (!await users.CheckPasswordAsync(user, request.Password ?? ""))
        {
            return ProblemResults.WithCodes(StatusCodes.Status400BadRequest, "Wrong password.", [WrongPassword]);
        }

        var problems = await accounts.DeleteAccountAsync(user);
        if (problems.Count > 0)
        {
            // Not expected: Identity refused. Nothing was deleted (see DeleteAccountAsync), so they can try again.
            logger.LogError("Deleting account {UserId} failed: {Codes}", user.Id, string.Join(", ", problems));
            return ProblemResults.WithCodes(
                StatusCodes.Status500InternalServerError, "The account couldn't be deleted. Please try again.", problems);
        }

        // The account is gone: tell the browser to delete the login cookie too.
        await signIn.SignOutAsync();
        return Results.NoContent();
    }
}
