namespace ProspectResearch.Api.Contracts;

// The JSON shapes for logging in and registering (see Endpoints/AuthEndpoints.cs).
// Like ApiContracts.cs, they're the "contract" with the website: change web/src/lib/api.ts too if you change them.

/// <summary>What the website sends to create an account. Every field is required.</summary>
public record RegisterRequest(string InviteCode, string Email, string Name, string Password);

/// <summary>What the website sends to log in.</summary>
public record LoginRequest(string Email, string Password);

/// <summary>Who is logged in. Sent back after logging in or registering, and by GET /api/auth/me.
/// Never contains the password or anything secret.</summary>
public record MeResponse(string Email, string Name, bool IsAdmin);
