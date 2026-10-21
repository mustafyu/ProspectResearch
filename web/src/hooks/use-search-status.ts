"use client";

import { useEffect, useState } from "react";
import { errorMessage, getSearch, isNotFound, isNotLoggedIn, type SearchStatusResponse } from "@/lib/api";

// How often to ask the API how the search is going.
const POLL_INTERVAL_MS = 1000;

/**
 * Follows one search until it's done. The API runs searches in the background, so we ask
 * "how far are you?" every second until it says "completed" or "failed".
 * (Starting a search happens on the search page; this hook only follows it, by its ID.)
 */
export function useSearchStatus(searchId: string) {
  const [status, setStatus] = useState<SearchStatusResponse | null>(null);
  const [error, setError] = useState<string | null>(null);
  // True if the API answered 401 (not logged in), so the page can say that instead of the English error.
  const [isLoggedOut, setIsLoggedOut] = useState(false);
  // True if the API answered 404: the search doesn't exist, or it's someone else's.
  const [notFound, setNotFound] = useState(false);

  // Poll while this component is on screen. The cleanup stops polling when the page closes.
  useEffect(() => {
    let cancelled = false;
    let timer: ReturnType<typeof setTimeout> | undefined;

    async function poll() {
      try {
        const latest = await getSearch(searchId);
        if (cancelled) return;
        setStatus(latest);
        if (latest.status === "completed" || latest.status === "failed") return; // done: stop polling
      } catch (e) {
        if (cancelled) return;
        setError(errorMessage(e));
        setIsLoggedOut(isNotLoggedIn(e));
        setNotFound(isNotFound(e));
        return; // e.g. the API is down, the search is unknown, or the login ran out: stop polling
      }
      timer = setTimeout(poll, POLL_INTERVAL_MS);
    }

    poll();

    return () => {
      cancelled = true;
      clearTimeout(timer);
    };
  }, [searchId]);

  const isRunning = error === null && (status === null || status.status === "queued" || status.status === "running");

  return { status, error, isLoggedOut, notFound, isRunning };
}
