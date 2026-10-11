"use client";

import Link from "next/link";
import { usePathname } from "next/navigation";
import { locales, type Locale } from "@/i18n/locales";
import { cn } from "@/lib/utils";

type Props = { current: Locale; label: string };

/** "NO | EN": switches language but stays on the same page, e.g. /no/about ↔ /en/about. */
export function LanguageSwitch({ current, label }: Props) {
  // The address of the current page. It needs the browser, which is why this is a client component.
  const pathname = usePathname();

  // Swap the first part of the address: "/no/about" → ["", "no", "about"] → "/en/about".
  function pathFor(locale: Locale) {
    const parts = pathname.split("/");
    parts[1] = locale;
    return parts.join("/");
  }

  return (
    <nav aria-label={label} className="flex items-center gap-1 text-sm">
      {locales.map((locale, index) => (
        <span key={locale} className="flex items-center gap-1">
          {index > 0 && <span className="text-muted-foreground">|</span>}
          <Link
            href={pathFor(locale)}
            aria-current={locale === current ? "true" : undefined}
            className={cn(
              "px-1 uppercase",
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
