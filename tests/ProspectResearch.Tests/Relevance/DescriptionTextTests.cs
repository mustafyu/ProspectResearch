using ProspectResearch.Core.Relevance;

namespace ProspectResearch.Tests.Relevance;

/// <summary>
/// Tests for DescriptionText.Shorten: e-mail addresses and phone numbers are removed (a contact person's details
/// shouldn't be saved), org numbers and amounts stay, and long texts are cut at a word.
/// </summary>
public class DescriptionTextTests
{
    [Fact]
    public void EmailsAndPhoneNumbers_AreRemoved()
    {
        var text = DescriptionText.Shorten("Spørsmål til kari.nordmann@kommune.no eller tlf. 712 34 567, +47 91234567 eller 22 33 44 55.");

        Assert.DoesNotContain("@", text);
        Assert.DoesNotContain("712 34 567", text);
        Assert.DoesNotContain("91234567", text);
        Assert.DoesNotContain("22 33 44 55", text);
        Assert.StartsWith("Spørsmål til", text);
    }

    [Fact]
    public void OrgNumbersAndAmounts_Stay()
    {
        var text = DescriptionText.Shorten("Notodden kommune (org.nr. 938 583 986) har en ramme på NOK 100 000 000.");

        Assert.Equal("Notodden kommune (org.nr. 938 583 986) har en ramme på NOK 100 000 000.", text);
    }

    [Fact]
    public void ALongText_IsCutAtAWord()
    {
        var text = DescriptionText.Shorten(string.Join(" ", Enumerable.Repeat("rehabilitering", 100)))!;

        Assert.True(text.Length <= DescriptionText.MaxLength + 1);
        Assert.EndsWith("rehabilitering…", text);
    }

    [Fact]
    public void LineBreaks_BecomeSpaces_AndEmptyIsNull()
    {
        Assert.Equal("Første linje. Andre linje.", DescriptionText.Shorten("Første linje.\n\n  Andre linje.\t"));
        Assert.Null(DescriptionText.Shorten("   "));
        Assert.Null(DescriptionText.Shorten(null));
    }
}
