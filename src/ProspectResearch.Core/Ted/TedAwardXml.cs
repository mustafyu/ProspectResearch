using System.Xml.Linq;

namespace ProspectResearch.Core.Ted;

/// <summary>A company in a TED award notice: its name and org number (either can be missing).</summary>
public record TedParty(string? Name, string? OrgNumber);

/// <summary>Who won an award, and who bid for it at all (the winners are among the bidders).</summary>
public record TedAwardParties(List<TedParty> Winners, List<TedParty> Bidders);

/// <summary>
/// Reads the winners from an award notice's full file (eForms XML, from TedClient.GetNoticeXmlAsync).
/// We need this because TED's search answer can't tell winners from bidders: its "winner-identifier" lists
/// every company that bid (checked on 5 notices, 2026-11-04). The file says exactly who signed a contract.
///
/// How the file links them, inside "NoticeResult":
///   SettledContract (a signed contract) → LotTender (the winning tender) → TenderingParty (who sent it)
///   → Tenderer → Organization (name + org number, in "Organizations").
/// A TenderingParty can be several companies bidding together; they all count as winners.
/// We only read company names and org numbers, never the contact persons the file also has.
/// </summary>
public static class TedAwardXml
{
    // XML names live in "namespaces": the same tag name can mean different things in different standards.
    // These are the eForms ones (efac) and the UBL ones it builds on (cac, cbc).
    private static readonly XNamespace Efac = "http://data.europa.eu/p27/eforms-ubl-extension-aggregate-components/1";
    private static readonly XNamespace Cac = "urn:oasis:names:specification:ubl:schema:xsd:CommonAggregateComponents-2";
    private static readonly XNamespace Cbc = "urn:oasis:names:specification:ubl:schema:xsd:CommonBasicComponents-2";

    /// <summary>
    /// The winners and bidders in one award notice. Empty lists when the file has no results (for example
    /// when nobody won). Throws System.Xml.XmlException if the text isn't XML at all.
    /// </summary>
    public static TedAwardParties Read(string xml)
    {
        var document = XDocument.Parse(xml);
        var result = document.Descendants(Efac + "NoticeResult").FirstOrDefault();
        if (result == null)
        {
            return new TedAwardParties([], []);
        }

        // ORG-0003 → (name, org number)
        var organisations = new Dictionary<string, TedParty>();
        foreach (var company in document.Descendants(Efac + "Organization").Select(o => o.Element(Efac + "Company")))
        {
            var id = IdOf(company?.Element(Cac + "PartyIdentification"));
            if (company != null && id != null)
            {
                var name = company.Element(Cac + "PartyName")?.Element(Cbc + "Name")?.Value.Trim();
                var orgNumber = company.Element(Cac + "PartyLegalEntity")?.Element(Cbc + "CompanyID")?.Value.Trim();
                // TryAdd keeps the first one if an ID appears twice, instead of throwing an error.
                organisations.TryAdd(id, new TedParty(Blank(name), Blank(orgNumber)));
            }
        }

        // TPA-0001 → [ORG-0003, ...]: the companies behind each bid.
        var companiesOfParty = new Dictionary<string, List<string>>();
        foreach (var party in result.Elements(Efac + "TenderingParty"))
        {
            var id = IdOf(party);
            if (id != null)
            {
                companiesOfParty.TryAdd(id, party.Elements(Efac + "Tenderer").Select(IdOf).OfType<string>().ToList());
            }
        }

        // TEN-0001 → TPA-0001: who sent each tender.
        var partyOfTender = new Dictionary<string, string>();
        foreach (var tender in result.Elements(Efac + "LotTender"))
        {
            var id = IdOf(tender);
            var party = IdOf(tender.Element(Efac + "TenderingParty"));
            if (id != null && party != null)
            {
                partyOfTender.TryAdd(id, party);
            }
        }

        // The tenders named in the signed contracts are the winning ones.
        var winningTenders = result.Elements(Efac + "SettledContract")
            .SelectMany(contract => contract.Elements(Efac + "LotTender"))
            .Select(IdOf)
            .OfType<string>();

        var winners = winningTenders
            .Select(tender => partyOfTender.GetValueOrDefault(tender))
            .OfType<string>()
            .SelectMany(party => companiesOfParty.GetValueOrDefault(party) ?? []);
        var bidders = companiesOfParty.Values.SelectMany(companies => companies);

        return new TedAwardParties(PartiesFor(winners, organisations), PartiesFor(bidders, organisations));
    }

    // Organisation IDs → companies, each company once, in order.
    private static List<TedParty> PartiesFor(IEnumerable<string> organisationIds, Dictionary<string, TedParty> organisations)
    {
        return organisationIds
            .Distinct()
            .Select(id => organisations.GetValueOrDefault(id))
            .OfType<TedParty>()
            .ToList();
    }

    // The text of an element's <cbc:ID> child, e.g. "ORG-0003". Null if it has none.
    private static string? IdOf(XElement? element)
    {
        return Blank(element?.Element(Cbc + "ID")?.Value.Trim());
    }

    // Empty text becomes null, so "unknown" always looks the same.
    private static string? Blank(string? text)
    {
        return string.IsNullOrEmpty(text) ? null : text;
    }
}
