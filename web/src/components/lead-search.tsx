"use client";

import { useEffect, useLayoutEffect, useState } from "react";
import { LeadList } from "@/components/lead-list";
import { LeadSetupForm } from "@/components/lead-setup-form";
import { useSession } from "@/components/session-provider";
import { Alert, AlertDescription } from "@/components/ui/alert";
import type { LeadTexts } from "@/i18n/dictionaries";
import type { Locale } from "@/i18n/locales";
import { ApiError, errorMessage, isNotLoggedIn, searchLeads, type LeadSearchRequest, type LeadSearchResponse } from "@/lib/api";

type Props = { lang: Locale; text: LeadTexts };

// The setup is remembered in this browser, so the user doesn't type it again next time. (Later it's saved in
// their account's settings, U1.) Only a convenience: if the browser blocks storage, the form simply starts empty.
const STORAGE_KEY = "leadSetup";
const EMPTY_SETUP: LeadSearchRequest = { rents: [], depots: [""], radiusKm: 30, includeBigContractors: false, includeOpeners: false };

/**
 * The new search page's client part: the setup form, then the lead list. The search is quick (the API only
 * reads collected events), so it answers straight away: no background job or progress bar.
 */
export function LeadSearch({ lang, text }: Props) {
  const { setMe } = useSession();
  const [setup, setSetup] = useState<LeadSearchRequest>(EMPTY_SETUP);
  const [result, setResult] = useState<LeadSearchResponse | null>(null);
  // Counts the searches: a new search gives the list a new "key", so it starts fresh (filter chip "Alle",
  // "Vis skjulte" closed) instead of keeping the last search's choices.
  const [searchNumber, setSearchNumber] = useState(0);
  const [isSearching, setIsSearching] = useState(false);
  const [error, setError] = useState<string | null>(null);

  // Load the remembered setup once, after the first render. It can't be read while rendering: the server
  // renders this page first and has no browser storage, so the first render must be the empty form on both
  // sides (otherwise React warns that server and browser drew different pages). The lint rule below warns
  // about setState in effects in general; reading the browser's storage once is the case effects are for.
  useEffect(() => {
    try {
      const saved = localStorage.getItem(STORAGE_KEY);
      // eslint-disable-next-line react-hooks/set-state-in-effect
      if (saved) setSetup({ ...EMPTY_SETUP, ...(JSON.parse(saved) as Partial<LeadSearchRequest>) });
    } catch {
      // Storage blocked or the saved text broken: start empty.
    }
  }, []);

  // Next.js keeps this page alive (hidden) when you navigate away (see web/CLAUDE.md): reset what shouldn't
  // survive that, like a "Searching…" button or an old error.
  useLayoutEffect(() => {
    return () => {
      setIsSearching(false);
      setError(null);
    };
  }, []);

  function changeSetup(next: LeadSearchRequest) {
    setSetup(next);
    try {
      localStorage.setItem(STORAGE_KEY, JSON.stringify(next));
    } catch {
      // Not remembered: fine.
    }
  }

  async function search() {
    const depots = setup.depots.map((d) => d.trim()).filter((d) => d !== "");
    // The API checks these too; checking here gives the message straight away.
    if (setup.rents.length === 0) return setError(text.errors.noRentals);
    if (depots.length === 0) return setError(text.errors.noDepots);

    setError(null);
    setIsSearching(true);
    try {
      setResult(await searchLeads({ ...setup, depots }));
      setSearchNumber((n) => n + 1);
    } catch (e) {
      if (isNotLoggedIn(e)) {
        setError(text.errors.loggedOut);
        setMe(null); // the menu shows "Log in" again
      } else if (e instanceof ApiError && e.codes.length > 0) {
        // The API's codes (e.g. "depotNotFound") have texts of their own; anything unexpected shows the API's message.
        const known = e.codes.map((code) => (text.errors as Record<string, string>)[code]).filter(Boolean);
        setError(known.length > 0 ? known.join(" ") : e.message);
      } else {
        setError(errorMessage(e));
      }
    } finally {
      setIsSearching(false);
    }
  }

  return (
    <div className="grid gap-8">
      <LeadSetupForm setup={setup} onChange={changeSetup} onSubmit={search} isSearching={isSearching} text={text} />
      {error && (
        <Alert variant="destructive">
          <AlertDescription>{error}</AlertDescription>
        </Alert>
      )}
      {result && <LeadList key={searchNumber} result={result} lang={lang} text={text} />}
    </div>
  );
}
