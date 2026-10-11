"use client";

import { usePathname } from "next/navigation";
import { LanguageLinks } from "@/components/language-links";
import type { Locale } from "@/i18n/locales";

type Props = { current: Locale; label: string };

/**
 * "NO | EN": switches language but stays on the same page, e.g. /no/about ↔ /en/about.
 * It reads the current address, so it must sit inside <Suspense> (see site-header.tsx).
 */
export function LanguageSwitch({ current, label }: Props) {
  // The address of the current page. It needs the browser, which is why this is a client component.
  const pathname = usePathname();

  // Swap the first part of the address: "/no/about" → ["", "no", "about"] → "/en/about".
  function pathFor(locale: Locale) {
    const parts = pathname.split("/");
    parts[1] = locale;
    return parts.join("/");
  }

  return <LanguageLinks current={current} label={label} hrefs={{ no: pathFor("no"), en: pathFor("en") }} />;
}
