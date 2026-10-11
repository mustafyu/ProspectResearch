"use client";

import { useState } from "react";
import Link from "next/link";
import { PlusIcon } from "lucide-react";
import { ProspectDetails } from "@/components/prospect-details";
import { ResultsSummary } from "@/components/results-summary";
import { ResultsTable } from "@/components/results-table";
import { SearchProgress } from "@/components/search-progress";
import { Alert, AlertDescription, AlertTitle } from "@/components/ui/alert";
import { buttonVariants } from "@/components/ui/button";
import { useSearchStatus } from "@/hooks/use-search-status";
import type { Prospect } from "@/lib/api";
import type { Locale } from "@/i18n/locales";

type Props = { lang: Locale; searchId: string };

/** Everything on the results page: progress while the search runs, then the results, table and details. */
export function SearchResultsView({ lang, searchId }: Props) {
  const { status, error, isRunning } = useSearchStatus(searchId);
  const [selected, setSelected] = useState<Prospect | null>(null);

  const result = status?.status === "completed" ? status.result : null;
  const failedMessage = status?.status === "failed" ? status.error : null;

  return (
    <div className="grid gap-8">
      <header className="flex flex-wrap items-center justify-between gap-4">
        <h1 className="text-2xl font-semibold tracking-tight">Search results</h1>
        <Link href={`/${lang}/app/search`} className={buttonVariants({ variant: "outline" })}>
          <PlusIcon /> New search
        </Link>
      </header>

      {isRunning && <SearchProgress status={status} />}

      {(error || failedMessage) && (
        <Alert variant="destructive">
          <AlertTitle>The search didn&apos;t work</AlertTitle>
          <AlertDescription>{error ?? failedMessage}</AlertDescription>
        </Alert>
      )}

      {result && (
        <section className="grid gap-6">
          <ResultsSummary result={result} searchId={searchId} />
          {result.prospects.length > 0 ? (
            <ResultsTable prospects={result.prospects} onSelect={setSelected} />
          ) : (
            <p className="text-muted-foreground">
              No companies matched. Try another municipality or a lower minimum number of employees.
            </p>
          )}
        </section>
      )}

      <ProspectDetails prospect={selected} onClose={() => setSelected(null)} />
    </div>
  );
}
