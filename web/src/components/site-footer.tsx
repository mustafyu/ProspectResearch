import Link from "next/link";
import type { Dictionary } from "@/i18n/dictionaries";
import type { Locale } from "@/i18n/locales";

type Props = { lang: Locale; dict: Dictionary };

/** The small bar at the bottom of every page, with the links people expect there. */
export function SiteFooter({ lang, dict }: Props) {
  const linkClass = "hover:text-foreground";

  return (
    // "mt-auto" pushes the footer to the bottom of the window on short pages.
    <footer className="mt-auto border-t">
      <div className="mx-auto flex w-full max-w-6xl flex-wrap gap-x-6 gap-y-2 px-4 py-6 text-sm text-muted-foreground">
        <span>{dict.site.name}</span>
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
    </footer>
  );
}
