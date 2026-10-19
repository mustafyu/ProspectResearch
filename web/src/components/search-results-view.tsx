"use client";

import { useEffect, useState } from "react";
import Link from "next/link";
import { PlusIcon } from "lucide-react";
import { ProspectDetails } from "@/components/prospect-details";
import { ResultsSummary } from "@/components/results-summary";
import { ResultsTable } from "@/components/results-table";
import { SearchProgress } from "@/components/search-progress";
import { useSession } from "@/components/session-provider";
import { Alert, AlertDescription, AlertTitle } from "@/components/ui/alert";
import { buttonVariants } from "@/components/ui/button";
import { useSearchStatus } from "@/hooks/use-search-status";
import type { SearchTexts } from "@/i18n/dictionaries";
import type { Locale } from "@/i18n/locales";
import type { Prospect } from "@/lib/api";

type Props = { lang: Locale; searchId: string; text: SearchTexts };

/** Everything on the results page: progress while the search runs, then the results, table and details. */
export function SearchResultsView({ lang, searchId, text }: Props) {
  const { status, error, isLoggedOut, isRunning } = useSearchStatus(searchId);
  const { setMe } = useSession();
  const [selected, setSelected] = useState<Prospect | null>(null);

  // The login ran out (or they logged out in another tab): forget the user, so the menu shows "Log in" again.
  useEffect(() => {
    if (isLoggedOut) setMe(null);
  }, [isLoggedOut, setMe]);

  const result = status?.status === "completed" ? status.result : null;
  const failedMessage = status?.status === "failed" ? status.error : null;

  // What the red box says, if anything: "not logged in" gets its own translated text.
  const errorTitle = isLoggedOut ? text.results.loggedOutTitle : text.results.failedTitle;
  const errorText = isLoggedOut ? text.results.loggedOut : (error ?? failedMessage);

  return (
    <div className="grid gap-8">
      <header className="flex flex-wrap items-center justify-between gap-4">
        <h1 className="text-2xl font-semibold tracking-tight">{text.results.title}</h1>
        <Link href={`/${lang}/app/search`} className={buttonVariants({ variant: "outline" })}>
          <PlusIcon /> {text.results.newSearch}
        </Link>
      </header>

      {isRunning && <SearchProgress status={status} text={text.progress} />}

      {errorText && (
        <Alert variant="destructive">
          <AlertTitle>{errorTitle}</AlertTitle>
          <AlertDescription>{errorText}</AlertDescription>
        </Alert>
      )}

      {result && (
        <section className="grid gap-6">
          <ResultsSummary result={result} searchId={searchId} lang={lang} text={text.results} />
          {result.prospects.length > 0 ? (
            <ResultsTable
              prospects={result.prospects}
              onSelect={setSelected}
              lang={lang}
              text={text.table}
              confidenceText={text.confidence}
            />
          ) : (
            <p className="text-muted-foreground">{text.results.noMatches}</p>
          )}
        </section>
      )}

      <ProspectDetails
        prospect={selected}
        onClose={() => setSelected(null)}
        lang={lang}
        text={text.details}
        confidenceText={text.confidence}
      />
    </div>
  );
}
