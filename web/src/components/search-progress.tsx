"use client";

import { useEffect, useState } from "react";
import { Progress } from "@/components/ui/progress";
import type { SearchTexts } from "@/i18n/dictionaries";
import { fill } from "@/i18n/fill";
import type { SearchStatusResponse } from "@/lib/api";

type Props = { status: SearchStatusResponse | null; text: SearchTexts["progress"] };

/**
 * Shows what the running search is doing, e.g. "Looking up contact info 12/30", with a progress bar
 * and the seconds since this page started following it, so it never looks frozen.
 */
export function SearchProgress({ status, text }: Props) {
  const progress = status?.progress;
  const seconds = useSecondsSinceShown();

  // The API sends a step code like "contactInfo"; we show our own text for it, in the page's language.
  // "Record<string, string>" lets us look a text up by any code. An unknown code falls back to the
  // API's English text, so a new step on the backend never shows up blank.
  const steps: Record<string, string> = text.steps;
  const stage =
    status?.status === "queued"
      ? text.queued
      : (progress && (steps[progress.step] ?? progress.stage)) || text.starting;

  // A percentage when the step has a count (e.g. 12 of 30 companies). Steps without one, like the AI
  // ranking (a single call to Claude), get a pulsing bar instead, so it's clear something is happening.
  const hasCount = progress !== undefined && progress.total > 0;
  const percent = hasCount ? Math.round((progress.done / progress.total) * 100) : null;

  return (
    <div className="grid gap-3 rounded-xl border p-5">
      <div className="flex items-baseline justify-between gap-4 text-sm">
        <span className="font-medium">{stage}…</span>
        <span className="shrink-0 tabular-nums text-muted-foreground">
          {hasCount && `${progress.done}/${progress.total} · `}
          {fill(text.elapsed, { seconds })}
        </span>
      </div>
      {percent !== null ? (
        <Progress value={percent} />
      ) : (
        // "animate-pulse" fades the bar in and out: Tailwind's built-in "still working" animation.
        <div className="h-1 w-full animate-pulse rounded-full bg-primary/60" />
      )}
      <p className="text-xs text-muted-foreground">{text.note}</p>
    </div>
  );
}

// Counts the seconds since this component first appeared, one tick per second.
function useSecondsSinceShown(): number {
  const [seconds, setSeconds] = useState(0);

  useEffect(() => {
    const timer = setInterval(() => setSeconds((s) => s + 1), 1000);
    return () => clearInterval(timer); // stop counting when the progress box goes away
  }, []);

  return seconds;
}
