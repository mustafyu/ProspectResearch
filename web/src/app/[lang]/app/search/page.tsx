import { NewSearch } from "@/components/new-search";
import { getPageTexts } from "@/i18n/dictionaries";

// /no/app/search: the search form. Submitting it starts a search and opens its results page.
export default async function SearchPage({ params }: PageProps<"/[lang]/app/search">) {
  const { lang } = await getPageTexts(params);

  return (
    <main className="mx-auto grid w-full max-w-6xl gap-8 px-4 py-10">
      <header className="grid gap-1">
        <h1 className="text-2xl font-semibold tracking-tight">New search</h1>
        <p className="text-muted-foreground">
          Find Norwegian construction companies worth contacting, with the reasons and evidence behind each one.
        </p>
      </header>
      <NewSearch lang={lang} />
    </main>
  );
}
