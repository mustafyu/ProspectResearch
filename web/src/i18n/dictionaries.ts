import type { Locale } from "./locales";

// Each language's texts, loaded only when that language is needed.
const dictionaries = {
  no: () => import("./no.json").then((module) => module.default),
  en: () => import("./en.json").then((module) => module.default),
};

// The shape of a dictionary, taken from no.json. Because both entries above must return this shape,
// TypeScript reports an error if en.json is missing a text that no.json has (or the other way round).
export type Dictionary = Awaited<ReturnType<(typeof dictionaries)["no"]>>;

/** All texts for one language. Use it in server components (pages and layouts), and pass texts down as props. */
export function getDictionary(locale: Locale): Promise<Dictionary> {
  return dictionaries[locale]();
}
