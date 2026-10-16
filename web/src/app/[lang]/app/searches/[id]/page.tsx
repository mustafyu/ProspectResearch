import { Suspense } from "react";
import { notFound } from "next/navigation";
import { SearchResultsView } from "@/components/search-results-view";
import { getDictionary } from "@/i18n/dictionaries";
import { hasLocale } from "@/i18n/locales";

// /no/app/searches/<id>: one search's progress and results. Refreshing the page keeps you here,
// because the search ID is in the address.

type Params = Promise<{ lang: string; id: string }>;

// The search ID is different for every search, so this page can't be built ahead of time like the others:
// the ID is only known when someone opens the page. Next.js wants code that reads such "request-time"
// values inside <Suspense>, which shows the fallback for the split second until it's ready.
export default function SearchResultsPage({ params }: { params: Params }) {
  return (
    <main className="mx-auto grid w-full max-w-6xl gap-8 px-4 py-10">
      <Suspense fallback={<p className="text-muted-foreground">…</p>}>
        <Results params={params} />
      </Suspense>
    </main>
  );
}

async function Results({ params }: { params: Params }) {
  const { lang, id } = await params;
  if (!hasLocale(lang)) notFound();

  const dict = await getDictionary(lang);
  return <SearchResultsView lang={lang} searchId={id} text={dict.search} />;
}
