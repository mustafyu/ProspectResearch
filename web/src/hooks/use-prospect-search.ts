"use client";

import { useEffect, useState } from "react";
import {
  errorMessage,
  getSearch,
  startSearch,
  type SearchStatusResponse,
  type StartSearchRequest,
} from "@/lib/api";

// How often to ask the API how the search is going.
const POLL_INTERVAL_MS = 1000;

/**
 * Starts a prospect search on the API and follows it until it's done.
 * The API runs searches in the background, so we start one, get its ID back,
 * and then ask "how far are you?" every second until it says "completed" or "failed".
 */
export function useProspectSearch() {
  const [searchId, setSearchId] = useState<string | null>(null);
  const [status, setStatus] = useState<SearchStatusResponse | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [isStarting, setIsStarting] = useState(false);

  async function start(request: StartSearchRequest) {
    setError(null);
    setStatus(null);
    setSearchId(null);
    setIsStarting(true);
    try {
      const started = await startSearch(request);
      setSearchId(started.searchId); // this starts the polling below
    } catch (e) {
      setError(errorMessage(e));
    } finally {
      setIsStarting(false);
    }
  }

  // Poll while there's a search. Runs again whenever searchId changes, and the cleanup
  // stops the old polling (e.g. when a new search starts or the page closes).
  useEffect(() => {
    if (searchId === null) return;
    const id = searchId;

    let cancelled = false;
    let timer: ReturnType<typeof setTimeout> | undefined;

    async function poll() {
      try {
        const latest = await getSearch(id);
        if (cancelled) return;
        setStatus(latest);
        if (latest.status === "completed" || latest.status === "failed") return; // done: stop polling
      } catch (e) {
        if (cancelled) return;
        setError(errorMessage(e));
        return; // the API is unreachable: stop polling, show the error
      }
      timer = setTimeout(poll, POLL_INTERVAL_MS);
    }

    poll();

    return () => {
      cancelled = true;
      clearTimeout(timer);
    };
  }, [searchId]);

  const isFinished = status?.status === "completed" || status?.status === "failed";
  const isRunning = isStarting || (searchId !== null && !isFinished && error === null);

  return { start, searchId, status, error, isRunning };
}
