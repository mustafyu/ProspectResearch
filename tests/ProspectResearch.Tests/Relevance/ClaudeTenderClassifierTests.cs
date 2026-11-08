using ProspectResearch.Core.Relevance;

namespace ProspectResearch.Tests.Relevance;

/// <summary>
/// Tests for the parts of ClaudeTenderClassifier that don't call Claude: reading its JSON answer and writing
/// the notices into the message. (The call itself is tried by hand: "check-tenders --max 3".)
/// </summary>
public class ClaudeTenderClassifierTests
{
    [Fact]
    public void TheAnswer_IsRead_UnclearAndUnknownKindsBecomeNull()
    {
        var answers = ClaudeTenderClassifier.ParseAnswer("""
            {"results": [
              {"id": "1", "kind": "civilWorks", "quote": "bussanlegg"},
              {"id": "2", "kind": "unclear", "quote": ""},
              {"id": "3", "kind": "spaceship", "quote": "noe"},
              {"id": "", "kind": "building", "quote": "skole"}
            ]}
            """)!;

        Assert.Equal(3, answers.Count); // the one without an id is dropped
        Assert.Equal(new TenderAnswer("1", WorkKind.CivilWorks, "bussanlegg"), answers[0]);
        Assert.Equal(new TenderAnswer("2", null, null), answers[1]);
        Assert.Null(answers[2].Kind);
    }

    [Fact]
    public void AnUnreadableAnswer_IsNull()
    {
        Assert.Null(ClaudeTenderClassifier.ParseAnswer("not json"));
        Assert.Null(ClaudeTenderClassifier.ParseAnswer("""{"something": "else"}"""));
    }

    [Fact]
    public void TheMessage_HasEveryNoticeWithItsId()
    {
        var message = ClaudeTenderClassifier.BuildUserMessage(
        [
            new TenderToCheck("1", "Storavatnet bussanlegg", "Bygging av bussanlegg.", "45000000,71000000"),
            new TenderToCheck("2", "Prosjekt 1276801", null, null),
        ]);

        Assert.Contains("<notice id=\"1\">", message);
        Assert.Contains("Title: Storavatnet bussanlegg", message);
        Assert.Contains("CPV codes: 45000000,71000000", message);
        Assert.Contains("<notice id=\"2\">", message);
        Assert.Contains("Description: none", message);
    }
}
