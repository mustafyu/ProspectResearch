// The filters above the results table, as plain functions: no React, no state.
// ResultsTable keeps one ProspectFilters object in its state and shows filterProspects(prospects, filters).

import type { Prospect } from "@/lib/api";

export type ProspectFilters = {
  text: string; // free text: matches name, place, industry, contact, address, website...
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

    return search === "" || searchableText(p).includes(search);
  });
}

// Everything the free-text filter looks in, as one lower-case text.
function searchableText(p: Prospect): string {
  return [
    p.name,
    p.orgNumber,
    p.municipality,
    p.address,
    p.industryCode,
    p.industryDescription,
    p.contact.name,
    p.contact.role,
    p.contact.email,
    p.contact.website,
  ]
    .join(" ")
    .toLowerCase();
}
