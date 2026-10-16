// The languages the website supports. They're the first part of every address: /no/... and /en/...
// No other imports here, so any file can use this one (the proxy, server pages and client components).

// "as const" makes TypeScript treat these as exact values ("no" | "en"), not just any string.
export const locales = ["no", "en"] as const;

export type Locale = (typeof locales)[number];

// Norwegian first: the customers are Norwegian salespeople.
export const defaultLocale: Locale = "no";

// The full language code browsers use for formatting numbers, e.g. 10,1 (Norwegian) vs 10.1 (English).
export const intlLocales: Record<Locale, string> = { no: "nb-NO", en: "en-GB" };

// True if the text is one of our languages. "value is Locale" tells TypeScript that afterwards
// it can treat the value as a Locale.
export function hasLocale(value: string): value is Locale {
  return (locales as readonly string[]).includes(value);
}
