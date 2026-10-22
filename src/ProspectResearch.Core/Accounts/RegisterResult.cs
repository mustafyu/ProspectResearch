namespace ProspectResearch.Core.Accounts;

/// <summary>
/// The outcome of AccountService.RegisterAsync: either the new user, or the reasons it failed.
/// The reasons are short codes (not sentences), so each app can show them in its own language.
/// </summary>
public class RegisterResult
{
    // The new user. Null when registration failed.
    public AppUser? User { get; private init; }

    // Why it failed. Our own codes (see RegisterErrors) and ASP.NET Core Identity's codes, such as
    // "PasswordTooShort", "InvalidEmail" or "DuplicateEmail". Empty when it worked.
    public List<string> ErrorCodes { get; private init; } = new();

    public bool Succeeded => User != null;

    // "private init" above means only this class can set those properties, through the two methods below.
    // That way a result is always either a success with a user, or a failure with at least one code.
    public static RegisterResult Success(AppUser user)
    {
        return new RegisterResult { User = user };
    }

    public static RegisterResult Failure(IEnumerable<string> errorCodes)
    {
        return new RegisterResult { ErrorCodes = errorCodes.ToList() };
    }

    public static RegisterResult Failure(string errorCode)
    {
        return Failure(new[] { errorCode });
    }
}

/// <summary>Our own error codes for registration. Identity adds its own (e.g. "PasswordTooShort").</summary>
public static class RegisterErrors
{
    public const string InvalidInvite = "invalidInvite";   // no invite with that code
    public const string InviteUsed = "inviteUsed";         // the code has already been used
    public const string InviteExpired = "inviteExpired";   // the code is too old
    public const string NameRequired = "nameRequired";     // no name given
    public const string NameTooLong = "nameTooLong";       // longer than AccountService.MaxNameLength
    public const string EmailTooLong = "emailTooLong";     // longer than AccountService.MaxEmailLength
}
