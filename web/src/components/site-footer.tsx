import Link from "next/link";
import type { Dictionary } from "@/i18n/dictionaries";
import type { Locale } from "@/i18n/locales";

type Props = { lang: Locale; dict: Dictionary };

/**
 * The bar at the bottom of every page, in the dark "ink" colour (see globals.css): the name on the left,
 * the links people expect, and the public sources the data comes from.
 */
export function SiteFooter({ lang, dict }: Props) {
  const linkClass = "hover:text-ink-foreground";

  return (
    // "mt-auto" pushes the footer to the bottom of the window on short pages. The top line separates it
    // from a dark section right above it (like the last one on the front page).
    <footer className="mt-auto border-t border-ink-border bg-ink text-ink-muted">
      <div className="mx-auto grid w-full max-w-6xl gap-4 px-4 py-8 text-sm sm:px-6 md:flex md:flex-wrap md:items-center md:justify-between">
        <div className="flex flex-wrap gap-x-6 gap-y-2">
          {/* No org number yet: add it here (and in the texts) once the company is registered. */}
          <span className="text-ink-foreground">{dict.site.name}</span>
          <Link href={`/${lang}/privacy`} className={linkClass}>
            {dict.footer.privacy}
          </Link>
          <Link href={`/${lang}/contact`} className={linkClass}>
            {dict.footer.contact}
          </Link>
          <Link href={`/${lang}/beta`} className={linkClass}>
            {dict.footer.beta}
          </Link>
        </div>
        <p>{dict.footer.sources}</p>
      </div>
    </footer>
  );
}
