"use client";

import { useEffect, useState } from "react";
import Link from "next/link";
import { useSession } from "@/components/session-provider";
import { Alert, AlertDescription } from "@/components/ui/alert";
import { Badge } from "@/components/ui/badge";
import { buttonVariants } from "@/components/ui/button";
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from "@/components/ui/table";
import type { SearchListTexts } from "@/i18n/dictionaries";
import { fill } from "@/i18n/fill";
import type { Locale } from "@/i18n/locales";
import { errorMessage, isNotLoggedIn, listSearches, type SearchStatus, type SearchSummary } from "@/lib/api";
import { formatDateTime, formatName, formatNumber } from "@/lib/format";

type Props = { lang: Locale; text: SearchListTexts };

// How each status looks: the badge styles from components/ui/badge.tsx.
const statusVariants: Record<SearchStatus, "default" | "secondary" | "outline" | "destructive"> = {
  completed: "default",
  running: "secondary",
  queued: "outline",
  failed: "destructive",
};

/**
 * The list on the "My searches" page (/no/app/searches): the user's searches, newest first,
 * each linking to its results page. It asks the API once when the page opens.
 */
export function SearchList({ lang, text }: Props) {
  const { setMe } = useSession();
  const [searches, setSearches] = useState<SearchSummary[] | null>(null); // null = still loading
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    let cancelled = false; // set when the page closes, so a late answer doesn't update a closed page

    listSearches()
      .then((list) => {
        if (!cancelled) setSearches(list);
      })
      .catch((e) => {
        if (cancelled) return;
        if (isNotLoggedIn(e)) {
          // The login ran out: say so, and forget the user so the menu shows "Log in" again.
          setError(text.loggedOut);
          setMe(null);
        } else {
          setError(fill(text.loadError, { error: errorMessage(e) }));
        }
      });

    return () => {
      cancelled = true;
    };
  }, [text, setMe]);

  if (error) {
    return (
      <Alert variant="destructive">
        <AlertDescription>{error}</AlertDescription>
      </Alert>
    );
  }

  if (searches === null) {
    return <p className="text-muted-foreground">{text.loading}</p>;
  }

  if (searches.length === 0) {
    return (
      <div className="grid justify-items-start gap-4">
        <p className="text-muted-foreground">{text.empty}</p>
        <Link href={`/${lang}/app/search`} className={buttonVariants()}>
          {text.startSearch}
        </Link>
      </div>
    );
  }

  return (
    <Table>
      <TableHeader>
        <TableRow>
          <TableHead>{text.date}</TableHead>
          <TableHead>{text.municipality}</TableHead>
          <TableHead>{text.product}</TableHead>
          <TableHead>{text.status}</TableHead>
          <TableHead className="text-right">{text.companies}</TableHead>
        </TableRow>
      </TableHeader>
      <TableBody>
        {searches.map((search) => (
          <TableRow key={search.searchId}>
            <TableCell>
              {/* The date is the link to the search's results page. */}
              <Link href={`/${lang}/app/searches/${search.searchId}`} className="font-medium underline-offset-4 hover:underline">
                {formatDateTime(search.createdAt, lang)}
              </Link>
            </TableCell>
            <TableCell>
              {/* The name, or the number if the API couldn't look the name up. */}
              {search.municipalityName ? formatName(search.municipalityName) : search.municipalityNumber}
            </TableCell>
            {/* Long descriptions are cut off with "…"; the full text shows when you hover over it. */}
            <TableCell className="max-w-xs truncate" title={search.productDescription}>
              {search.productDescription || <span className="text-muted-foreground">{text.withoutAi}</span>}
            </TableCell>
            <TableCell>
              <Badge variant={statusVariants[search.status]}>{text.statuses[search.status]}</Badge>
            </TableCell>
            <TableCell className="text-right">
              {search.status === "completed" ? formatNumber(search.prospectCount, lang) : "–"}
            </TableCell>
          </TableRow>
        ))}
      </TableBody>
    </Table>
  );
}
