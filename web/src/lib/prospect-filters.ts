// The filters above the results table, as plain functions: no React, no state.
// ResultsTable keeps one ProspectFilters object in its state and shows filterProspects(prospects, filters).

import type { Prospect } from "@/lib/api";

export type ProspectFilters = {
  text: string; // the start of words in the company name, e.g. "bygg" or "oslo bygg" (see nameMatches)
  goodFitOnly: boolean; // hide the ones the AI called a weak fit
  withEmailOnly: boolean;
  withWebsiteOnly: boolean;
  withContactOnly: boolean; // a registered contact person
  growingOnly: boolean; // revenue grew compared to the year before
};

/** No filters: everything is shown. Also what "Reset filters" goes back to. */
export const noFilters: ProspectFilters = {
  text: "",
  goodFitOnly: false,
  withEmailOnly: false,
  withWebsiteOnly: false,
  withContactOnly: false,
  growingOnly: false,
};

/** True if any filter is on (then the table shows a "Reset filters" button). */
export function hasActiveFilters(filters: ProspectFilters): boolean {
  return (
    filters.text.trim() !== "" ||
    filters.goodFitOnly ||
    filters.withEmailOnly ||
    filters.withWebsiteOnly ||
    filters.withContactOnly ||
    filters.growingOnly
  );
}

/** The prospects that pass every filter that's on, in the same order as they came in. */
export function filterProspects(prospects: Prospect[], filters: ProspectFilters): Prospect[] {
  const search = filters.text.trim().toLowerCase();

  return prospects.filter((p) => {
    if (filters.goodFitOnly && p.goodFit === false) return false;
    if (filters.withEmailOnly && p.contact.email === "") return false;
    if (filters.withWebsiteOnly && p.contact.website === "") return false;
    if (filters.withContactOnly && p.contact.name === "") return false;
    // "?? 0": a company without accounts has no growth we know of, so it doesn't count as growing.
    if (filters.growingOnly && (p.accounts?.growthPercent ?? 0) <= 0) return false;

    return search === "" || nameMatches(p.name, search);
  });
}

// Legal forms say nothing about which company it is (almost every name ends with "AS"), so they're skipped.
const legalForms = new Set(["as", "asa", "nuf", "ans", "da", "sa", "ba", "enk"]);

// True if every word typed is the start of a word in the company name (capitals don't matter).
// "b" finds "Betonmast Oslo AS" and "N P Bygg AS", but not "Peab Anlegg AS" (the b is inside a word);
// "oslo bygg" finds "Oslo Bygginnredning AS". Only the name is searched: "oslo" doesn't find every company in Oslo.
function nameMatches(name: string, search: string): boolean {
  const nameWords = name
    .toLowerCase()
    .split(/[\s\-/&.,()]+/) // words are separated by spaces, dashes, slashes, "&", dots, commas and brackets
    .filter((word) => word !== "" && !legalForms.has(word));

  return search.split(/\s+/).every((typed) => nameWords.some((word) => word.startsWith(typed)));
}
