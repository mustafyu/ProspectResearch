"use client";

import { useState } from "react";
import { ProspectDetails } from "@/components/prospect-details";
import { ResultsSummary } from "@/components/results-summary";
import { ResultsTable } from "@/components/results-table";
import { SearchForm } from "@/components/search-form";
import { SearchProgress } from "@/components/search-progress";
import { Alert, AlertDescription, AlertTitle } from "@/components/ui/alert";
import { useProspectSearch } from "@/hooks/use-prospect-search";
import type { Prospect } from "@/lib/api";

// The whole app is this one page: search form → progress → results table → details panel.
// "use client" (above) makes it run in the browser, because it uses state and talks to the API from there.
export default function HomePage() {
  const { start, searchId, status, error, isRunning } = useProspectSearch();
  const [selected, setSelected] = useState<Prospect | null>(null);

  const result = status?.status === "completed" ? status.result : null;
  const failedMessage = status?.status === "failed" ? status.error : null;

  return (
    <main className="mx-auto grid w-full max-w-6xl gap-8 px-4 py-10">
      <header className="grid gap-1">
        <h1 className="text-2xl font-semibold tracking-tight">Prospect Research</h1>
        <p className="text-muted-foreground">
          Find Norwegian construction companies worth contacting, with the reasons and evidence behind each one.
        </p>
      </header>

      <SearchForm onSearch={start} isRunning={isRunning} />

      {isRunning && <SearchProgress status={status} />}

      {(error || failedMessage) && (
        <Alert variant="destructive">
          <AlertTitle>The search didn&apos;t work</AlertTitle>
          <AlertDescription>{error ?? failedMessage}</AlertDescription>
        </Alert>
      )}

      {result && searchId && (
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
    </main>
  );
}
