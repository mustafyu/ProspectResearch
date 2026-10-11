// Small helpers for showing numbers and names nicely. Pure functions: no React, no state.

// 10_112_892_000 → "NOK 10.1 bn". Same rules as MoneyText.cs in the C# Core, so both sides look alike.
export function formatNok(amount: number): string {
  const size = Math.abs(amount);
  if (size >= 1_000_000_000) return `NOK ${(amount / 1_000_000_000).toFixed(1)} bn`;
  if (size >= 1_000_000) return `NOK ${trimZero((amount / 1_000_000).toFixed(1))} M`;
  if (size >= 1_000) return `NOK ${Math.round(amount / 1_000)} k`;
  return `NOK ${amount}`;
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

// "high" → "High".
export function capitalize(text: string): string {
  return text.charAt(0).toUpperCase() + text.slice(1);
}

// "120.0" → "120", "10.5" → "10.5".
function trimZero(text: string): string {
  return text.endsWith(".0") ? text.slice(0, -2) : text;
}
