using System.Xml;
using ProspectResearch.Core.Ted;

namespace ProspectResearch.Tests.Ted;

/// <summary>
/// Tests for TedAwardXml on two real award files saved in Fixtures/ (fetched 2026-11-04, contact persons
/// removed): the winners must be the companies with a signed contract, not everyone who bid.
/// </summary>
public class TedAwardXmlTests
{
    private static TedAwardParties ReadFixture(string publicationNumber)
    {
        return TedAwardXml.Read(File.ReadAllText(FakeTed.FixturePath($"ted-notice-{publicationNumber}.xml")));
    }

    [Fact]
    public void Read_TwoBidders_OneSignedContract_GivesOnlyTheWinner()
    {
        // Bane NOR's bridge renewal: BMO Entreprenør and Consolvo bid, BMO got the contract.
        var parties = ReadFixture("725241-2026");

        Assert.Equal([new TedParty("BMO Entreprenør AS", "976098412")], parties.Winners);
        Assert.Equal(["BMO Entreprenør AS", "Consolvo AS"], parties.Bidders.Select(b => b.Name).Order());
    }

    [Fact]
    public void Read_ParallelFrameworkAgreements_GivesBothWinners()
    {
        // Statsbygg's electrical framework in Stavanger: two contracts, one per winner.
        var parties = ReadFixture("714650-2026");

        Assert.Equal(
            [new TedParty("SOLLAND ELEKTRO AS", "943506698"), new TedParty("Rogaland Elektro AS", "981513886")],
            parties.Winners);
    }

    [Fact]
    public void Read_AFileWithoutResults_GivesNoWinners()
    {
        var parties = TedAwardXml.Read("""<ContractNotice xmlns="urn:oasis:names:specification:ubl:schema:xsd:ContractNotice-2" />""");

        Assert.Empty(parties.Winners);
        Assert.Empty(parties.Bidders);
    }

    [Fact]
    public void Read_TextThatIsNotXml_Throws()
    {
        Assert.Throws<XmlException>(() => TedAwardXml.Read("<html>Service unavailable"));
    }
}
