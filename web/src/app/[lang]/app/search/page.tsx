import { LeadSearch } from "@/components/lead-search";
import { getPageTexts } from "@/i18n/dictionaries";

// /no/app/search: the search (E6c). The rental firm's setup (what they rent, depots, distance), then the leads.
// Styled like the rest of the site (see globals.css): a plain heading, thin lines, no cards.
export default async function SearchPage({ params }: PageProps<"/[lang]/app/search">) {
  const { lang, dict } = await getPageTexts(params);
  const text = dict.leads;

  return (
    <main className="mx-auto grid w-full max-w-6xl gap-10 px-4 py-12 sm:px-6">
      <header className="grid max-w-2xl gap-2">
        <h1 className="text-3xl font-medium">{text.title}</h1>
        <p className="text-muted-foreground">{text.subtitle}</p>
      </header>
      {/* The search is a client component, so it gets its texts as a prop from this server page. */}
      <LeadSearch lang={lang} text={text} />
    </main>
  );
}
