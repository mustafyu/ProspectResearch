// Small helpers for showing numbers and names nicely. Pure functions: no React, no state.

import { intlLocales, type Locale } from "@/i18n/locales";

// 10_112_892_000 → "10,1 mrd. kr" (Norwegian) or "NOK 10.1bn" (English).
// Intl.NumberFormat is built into every browser and knows how each language writes money.
export function formatNok(amount: number, lang: Locale): string {
  return new Intl.NumberFormat(intlLocales[lang], {
    style: "currency",
    currency: "NOK",
    notation: "compact", // "10,1 mrd." instead of "10 112 892 000"
    maximumFractionDigits: 1,
  }).format(amount);
}

// 9412 → "9 412" (Norwegian) or "9,412" (English).
export function formatNumber(value: number, lang: Locale): string {
  return value.toLocaleString(intlLocales[lang]);
}

// "2026-10-21T09:30:00Z" → "21. okt. 2026, 11:30" (Norwegian) or "21 Oct 2026, 11:30" (English),
// in the user's own time zone: the API sends UTC (world time), and the browser knows where the user is.
export function formatDateTime(isoTime: string, lang: Locale): string {
  return new Intl.DateTimeFormat(intlLocales[lang], { dateStyle: "medium", timeStyle: "short" }).format(new Date(isoTime));
}

// "2026-10-31T23:00:00Z" → "1. november 2026" (Norwegian) or "1 November 2026" (English), in the user's time zone.
export function formatDate(isoTime: string, lang: Locale): string {
  return new Intl.DateTimeFormat(intlLocales[lang], { dateStyle: "long" }).format(new Date(isoTime));
}

// 23.4 → "+23%", -12.6 → "-13%".
export function formatPercent(percent: number): string {
  const rounded = Math.round(percent);
  return `${rounded > 0 ? "+" : ""}${rounded}%`;
}

// Brønnøysund writes names in capitals: "AURSKOG-HØLAND" → "Aurskog-Høland", "AF GRUPPEN NORGE AS" → "Af Gruppen Norge AS".
// Legal forms (AS, ASA, NUF...) stay in capitals.
const legalForms = new Set(["AS", "ASA", "NUF", "ANS", "DA", "SA", "BA", "ENK"]);

export function formatName(name: string): string {
  return name
    .toLowerCase()
    .replace(/(^|[\s\-/(])(\p{L})/gu, (_match, before: string, letter: string) => before + letter.toUpperCase())
    .split(" ")
    .map((word) => (legalForms.has(word.toUpperCase()) ? word.toUpperCase() : word))
    .join(" ");
}

