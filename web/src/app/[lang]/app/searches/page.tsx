import Link from "next/link";
import { PlusIcon } from "lucide-react";
import { SearchList } from "@/components/search-list";
import { buttonVariants } from "@/components/ui/button";
import { getPageTexts } from "@/i18n/dictionaries";

// /no/app/searches: "My searches", the logged-in user's saved searches.
// The heading is built ahead of time like other pages; the list itself is a client component,
// because only the browser (with the login cookie) can ask the API for this user's searches.
export default async function SearchesPage({ params }: PageProps<"/[lang]/app/searches">) {
  const { lang, dict } = await getPageTexts(params);
  const text = dict.searches;

  return (
    <main className="mx-auto grid w-full max-w-6xl gap-8 px-4 py-10">
      <header className="flex flex-wrap items-center justify-between gap-4">
        <div className="grid gap-1">
          <h1 className="text-2xl font-semibold tracking-tight">{text.title}</h1>
          <p className="text-muted-foreground">{text.subtitle}</p>
        </div>
        <Link href={`/${lang}/app/search`} className={buttonVariants({ variant: "outline" })}>
          <PlusIcon /> {text.newSearch}
        </Link>
      </header>
      <SearchList lang={lang} text={text} />
    </main>
  );
}
