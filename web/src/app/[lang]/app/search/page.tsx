import { NewSearch } from "@/components/new-search";
import { getPageTexts } from "@/i18n/dictionaries";

// /no/app/search: the search form. Submitting it starts a search and opens its results page.
export default async function SearchPage({ params }: PageProps<"/[lang]/app/search">) {
  const { lang, dict } = await getPageTexts(params);
  const text = dict.search;

  return (
    <main className="mx-auto grid w-full max-w-6xl gap-8 px-4 py-10">
      <header className="grid gap-1">
        <h1 className="text-2xl font-semibold tracking-tight">{text.newSearch.title}</h1>
        <p className="text-muted-foreground">{text.newSearch.subtitle}</p>
      </header>
      {/* The form is a client component, so it gets its texts as a prop from this server page. */}
      <NewSearch lang={lang} text={text.form} />
    </main>
  );
}
