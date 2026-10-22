"use client";

import { useLayoutEffect, useState } from "react";
import { useRouter } from "next/navigation";
import { AiUsageNote } from "@/components/ai-usage-note";
import { SearchForm, type SearchFormValues } from "@/components/search-form";
import { useSession } from "@/components/session-provider";
import { Alert, AlertDescription } from "@/components/ui/alert";
import { errorMessage, isAiLimitReached, isNotLoggedIn, isTooManyActiveSearches, startSearch } from "@/lib/api";
import type { SearchTexts } from "@/i18n/dictionaries";
import type { Locale } from "@/i18n/locales";

type Props = { lang: Locale; text: SearchTexts["form"] };

/**
 * The search form plus what happens when you submit it: start the search on the API,
 * then go to the results page for that search (/no/app/searches/<id>), which follows its progress.
 */
export function NewSearch({ lang, text }: Props) {
  const router = useRouter();
  const { setMe } = useSession();
  const [isStarting, setIsStarting] = useState(false);
  const [error, setError] = useState<string | null>(null);

  // Next.js keeps this page alive (hidden) when you navigate away, with all its state, and shows it again
  // when you come back (see web/CLAUDE.md). The cleanup below runs just before it's hidden: without it,
  // "Starting the search…" would still be showing, with a locked button, when you click "New search".
  // The form's own values (municipality, employees...) are kept on purpose: handy for the next search.
  useLayoutEffect(() => {
    return () => {
      setIsStarting(false);
      setError(null);
    };
  }, []);

  async function handleSearch(values: SearchFormValues) {
    setError(null);
    setIsStarting(true);
    try {
      // "...values" copies all the form's fields; we add the page's language for the AI's reasons.
      const { searchId } = await startSearch({ ...values, language: lang });
      // router.push changes the page without a full reload, like clicking a link.
      router.push(`/${lang}/app/searches/${searchId}`);
    } catch (e) {
      if (isNotLoggedIn(e)) {
        // The login ran out (or they logged out in another tab). Say so, and forget the user,
        // so the menu shows "Log in" again.
        setError(text.loggedOut);
        setMe(null);
      } else if (isAiLimitReached(e)) {
        // This month's AI searches are used up. A search without AI still works, so say how.
        setError(text.aiLimitReached);
      } else if (isTooManyActiveSearches(e)) {
        // Two of their searches are already waiting or running: wait for one to finish.
        setError(text.tooManyActive);
      } else {
        setError(errorMessage(e));
      }
      setIsStarting(false);
    }
  }

  return (
    <div className="grid gap-6">
      <AiUsageNote lang={lang} text={text} />
      <SearchForm onSearch={handleSearch} isRunning={isStarting} text={text} />
      {error && (
        <Alert variant="destructive">
          <AlertDescription>{error}</AlertDescription>
        </Alert>
      )}
    </div>
  );
}
