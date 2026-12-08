import Link from "next/link";
import { locales, type Locale } from "@/i18n/locales";
import { cn } from "@/lib/utils";

type Props = {
  current: Locale;
  label: string;
  // Where each language's link goes, e.g. { no: "/no/about", en: "/en/about" }.
  hrefs: Record<Locale, string>;
};

/**
 * How the "NO | EN" switch looks. No hooks here, so it works both on the server and in the browser:
 * LanguageSwitch uses it with links to the same page, and the menu uses it as a simple fallback.
 */
export function LanguageLinks({ current, label, hrefs }: Props) {
  return (
    <nav aria-label={label} className="flex items-center gap-1 text-sm">
      {locales.map((locale, index) => (
        <span key={locale} className="flex items-center gap-1">
          {index > 0 && <span className="text-muted-foreground">|</span>}
          <Link
            href={hrefs[locale]}
            aria-current={locale === current ? "true" : undefined}
            // A little room on the "|" side only (a bigger tap area), so "NO" starts on the same edge as
            // the links above it in the phone menu.
            className={cn(
              "uppercase",
              index > 0 && "pl-1",
              index < locales.length - 1 && "pr-1",
              locale === current ? "font-semibold" : "text-muted-foreground hover:text-foreground",
            )}
          >
            {locale}
          </Link>
        </span>
      ))}
    </nav>
  );
}
