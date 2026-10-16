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

