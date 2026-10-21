"use client";

import { useEffect, useState } from "react";
import { Alert, AlertDescription } from "@/components/ui/alert";
import type { SearchTexts } from "@/i18n/dictionaries";
import { fill } from "@/i18n/fill";
import type { Locale } from "@/i18n/locales";
import { getUsage, type Usage } from "@/lib/api";
import { formatDate } from "@/lib/format";

type Props = { lang: Locale; text: SearchTexts["form"] };

/**
 * A line above the search form: "7 of 10 AI searches left this month", or a notice when none are left.
 * Shows nothing for users without a limit (admins). It's only a hint: the API checks the limit itself
 * when a search is started (see NewSearch for that message).
 */
export function AiUsageNote({ lang, text }: Props) {
  const [usage, setUsage] = useState<Usage | null>(null);

  useEffect(() => {
    let cancelled = false; // set when the page closes, so a late answer doesn't update a closed page

    getUsage()
      .then((latest) => {
        if (!cancelled) setUsage(latest);
      })
      // If it can't be loaded, just don't show the line: the form still works, and the API still checks.
      .catch(() => {});

    return () => {
      cancelled = true;
    };
  }, []);

  if (usage === null || usage.aiSearchLimit === null) {
    return null;
  }

  const left = Math.max(0, usage.aiSearchLimit - usage.aiSearchesUsed);
  const values = { left, limit: usage.aiSearchLimit, date: formatDate(usage.resetsAt, lang) };

  if (left === 0) {
    return (
      <Alert>
        <AlertDescription>{fill(text.aiNoneLeft, values)}</AlertDescription>
      </Alert>
    );
  }

  return <p className="text-sm text-muted-foreground">{fill(text.aiRemaining, values)}</p>;
}
