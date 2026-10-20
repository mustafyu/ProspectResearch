using System.Text.RegularExpressions;
using ProspectResearch.Core.Accounts;

namespace ProspectResearch.Tests.Accounts;

/// <summary>
/// Tests for the invite code texts: making new codes (InviteCode.GenerateCode) and tidying the code a
/// person types on the sign-up page (AccountService.NormalizeCode). Registering itself is tested separately.
/// </summary>
public class InviteCodeTests
{
    // 3 groups of 4 characters from the code alphabet: capital letters and the digits 2-9.
    private static readonly Regex CodeFormat = new("^[A-Z2-9]{4}-[A-Z2-9]{4}-[A-Z2-9]{4}$");

    // People type codes in many ways; they must all become the stored form "K7QM-4XPA-9TRF".
    [Theory]
    [InlineData("K7QM-4XPA-9TRF")]
    [InlineData("k7qm-4xpa-9trf")]     // small letters
    [InlineData("k7qm 4xpa 9trf")]     // spaces instead of dashes
    [InlineData("K7QM4XPA9TRF")]       // no separators
    [InlineData("  K7QM-4XPA-9TRF  ")] // spaces around it, e.g. when copied from an email
    public void NormalizeCode_AcceptsTheWaysPeopleTypeIt(string typed)
    {
        Assert.Equal("K7QM-4XPA-9TRF", AccountService.NormalizeCode(typed));
    }

    // A code with the wrong length can't be real: it's left as it is (in capitals), so it simply won't match.
    [Theory]
    [InlineData("abc", "ABC")]
    [InlineData("K7QM-4XPA", "K7QM4XPA")]
    [InlineData("", "")]
    public void NormalizeCode_WrongLength_IsLeftUnformatted(string typed, string expected)
    {
        Assert.Equal(expected, AccountService.NormalizeCode(typed));
    }

    [Fact]
    public void GenerateCode_HasTheRightFormat_AndNoLookAlikeCharacters()
    {
        // Codes are random, so check many of them.
        for (var i = 0; i < 200; i++)
        {
            var code = InviteCode.GenerateCode();

            Assert.Matches(CodeFormat, code);
            // 0/O and 1/I/L are easy to mix up when typed by hand, so they're never used.
            Assert.DoesNotContain(code, c => "0O1IL".Contains(c));
        }
    }

    [Fact]
    public void GenerateCode_GivesDifferentCodes()
    {
        var codes = Enumerable.Range(0, 200).Select(_ => InviteCode.GenerateCode()).ToList();

        // Distinct() removes duplicates: if none were removed, all 200 codes were different.
        Assert.Equal(codes.Count, codes.Distinct().Count());
    }

    [Fact]
    public void GenerateCode_IsAlreadyNormalized()
    {
        // What we hand out must be exactly what NormalizeCode looks up, or new codes would never match.
        var code = InviteCode.GenerateCode();

        Assert.Equal(code, AccountService.NormalizeCode(code));
    }
}
