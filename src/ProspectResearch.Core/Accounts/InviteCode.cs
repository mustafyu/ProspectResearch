using System.Security.Cryptography;

namespace ProspectResearch.Core.Accounts;

/// <summary>
/// A one-time code that lets one person create an account. Sign-up is invite-only for now,
/// because AI searches cost money and there are no payments yet.
/// </summary>
public class InviteCode
{
    // The database's own number for the row (EF Core uses a property called "Id" as the key automatically).
    public int Id { get; set; }

    // The code itself, e.g. "K7QM-4XPA-9TRF". Unique: no two invites share a code.
    public string Code { get; set; } = "";

    // Who it's for, so you remember why you made it, e.g. "Ola at Firma AS".
    public string Note { get; set; } = "";

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // After this time the code no longer works.
    public DateTime ExpiresAt { get; set; }

    // Filled in when someone uses the code. A used code can't be used again.
    public DateTime? UsedAt { get; set; }
    public string? UsedByUserId { get; set; }

    // "=>" makes these calculated, not stored (EF Core only stores properties with a "set").
    public bool IsUsed => UsedAt != null;
    public bool IsExpired => DateTime.UtcNow > ExpiresAt;

    // Letters and digits that are hard to mix up when typed by hand: no 0/O, 1/I/L.
    private const string Alphabet = "ABCDEFGHJKMNPQRSTUVWXYZ23456789";

    /// <summary>
    /// Makes a new random code like "K7QM-4XPA-9TRF". RandomNumberGenerator is the secure kind of random:
    /// unlike Random, its results can't be predicted, so nobody can guess the next code.
    /// </summary>
    public static string GenerateCode()
    {
        var characters = new char[12];
        for (var i = 0; i < characters.Length; i++)
        {
            characters[i] = Alphabet[RandomNumberGenerator.GetInt32(Alphabet.Length)];
        }

        var code = new string(characters);
        return $"{code[..4]}-{code[4..8]}-{code[8..]}";
    }
}
