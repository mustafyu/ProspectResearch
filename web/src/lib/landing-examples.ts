// The real examples on the landing page ("Eksempler fra de siste ukene"): contracts won by small and
// medium contractors, copied by hand from our own collected data (Doffin) on 2026-11-24. Each one links
// to its public notice, so a visitor can check it. They're not customers of ours and the page doesn't
// say they are: it only shows what the public notice says.
// To update: pick new rows (recent contract wins, one winner, not a big contractor, with a value) and
// copy the facts exactly as the notice has them. Never invent or round up a fact.

export type LandingExample = {
  /** The winner, as Brønnøysund registers it (formatName makes "BRUN BYGG AS" → "Brun Bygg AS"). */
  company: string;
  /** The contract, word for word from the notice. */
  title: string;
  /** Who bought it. */
  buyer: string;
  /** The contract's value in NOK, as the notice gives it. */
  valueNok: number;
  /** Where it was published and when (yyyy-mm-dd). */
  source: "Doffin" | "TED";
  publishedOn: string;
  /** The public notice. */
  url: string;
};

export const landingExamples: LandingExample[] = [
  {
    company: "SØVIK & SKÅRAVIK AS",
    title: "Anskaffelse - Nytt verkstedbygg (2), 2026",
    buyer: "Attvin AS",
    valueNok: 18_000_000,
    source: "Doffin",
    publishedOn: "2026-09-23",
    url: "https://www.doffin.no/notices/2026-114892",
  },
  {
    company: "BRUN BYGG AS",
    title: "Totalentreprise for omsorgsbustader Røyskattlia 18",
    buyer: "Lom kommune",
    valueNok: 76_700_000,
    source: "Doffin",
    publishedOn: "2026-10-05",
    url: "https://www.doffin.no/notices/2026-115372",
  },
  {
    company: "HSH ENTREPRENØR AS",
    title: "Totalentreprise for Marisberg bofelleskap",
    buyer: "Arendal kommune",
    valueNok: 22_000_000,
    source: "Doffin",
    publishedOn: "2026-10-29",
    url: "https://www.doffin.no/notices/2026-116839",
  },
];
