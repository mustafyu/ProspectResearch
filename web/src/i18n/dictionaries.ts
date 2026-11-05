import { notFound } from "next/navigation";
import { hasLocale, type Locale } from "./locales";

// Each language's texts, loaded only when that language is needed.
const dictionaries = {
  no: () => import("./no.json").then((module) => module.default),
  en: () => import("./en.json").then((module) => module.default),
};

// The shape of a dictionary, taken from no.json. Because both entries above must return this shape,
// TypeScript reports an error if en.json is missing a text that no.json has (or the other way round).
export type Dictionary = Awaited<ReturnType<(typeof dictionaries)["no"]>>;

// The texts for the search screens. Client components import this type to describe their "text" prop.
export type SearchTexts = Dictionary["search"];

// The texts for the new search (setup form and lead list).
export type LeadTexts = Dictionary["leads"];

// The texts for the "My searches" page.
export type SearchListTexts = Dictionary["searches"];

// The texts for the settings page (change password, delete account).
export type SettingsTexts = Dictionary["settings"];

// The texts for the login and sign-up pages.
export type LoginTexts = Dictionary["auth"]["login"];
export type SignupTexts = Dictionary["auth"]["signup"];

/** All texts for one language. Use it in server components (pages and layouts), and pass texts down as props. */
export function getDictionary(locale: Locale): Promise<Dictionary> {
  return dictionaries[locale]();
}

/**
 * What almost every page starts with: read the language from the address, check it,
 * and load its texts. An unknown language (e.g. /fr/about) shows "page not found".
 * Usage in a page: const { lang, dict } = await getPageTexts(params);
 */
export async function getPageTexts(params: Promise<{ lang: string }>): Promise<{ lang: Locale; dict: Dictionary }> {
  const { lang } = await params;
  if (!hasLocale(lang)) notFound();

  return { lang, dict: await getDictionary(lang) };
}
