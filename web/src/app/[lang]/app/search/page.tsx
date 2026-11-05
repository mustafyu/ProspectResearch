import { LeadSearch } from "@/components/lead-search";
import { getPageTexts } from "@/i18n/dictionaries";

// /no/app/search: the search (E6c). The rental firm's setup (what they rent, depots, distance), then the leads.
export default async function SearchPage({ params }: PageProps<"/[lang]/app/search">) {
  const { lang, dict } = await getPageTexts(params);
  const text = dict.leads;

  return (
    <main className="mx-auto grid w-full max-w-6xl gap-8 px-4 py-10">
      <header className="grid gap-1">
        <h1 className="text-2xl font-semibold tracking-tight">{text.title}</h1>
        <p className="text-muted-foreground">{text.subtitle}</p>
      </header>
      {/* The search is a client component, so it gets its texts as a prop from this server page. */}
      <LeadSearch lang={lang} text={text} />
    </main>
  );
}
