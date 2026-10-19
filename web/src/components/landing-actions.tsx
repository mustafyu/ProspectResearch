"use client";

import Link from "next/link";
import { useSession } from "@/components/session-provider";
import { buttonVariants } from "@/components/ui/button";
import type { Dictionary } from "@/i18n/dictionaries";
import type { Locale } from "@/i18n/locales";
import { cn } from "@/lib/utils";

type Props = { lang: Locale; text: Dictionary["landing"] };

/**
 * The buttons at the top of the landing page. They depend on who is logged in, which only the
 * browser knows (it asks the API), so this is a client component inside the server-built page:
 * logged out: "Log in" + "Request access"; logged in: "Start a search".
 */
export function LandingActions({ lang, text }: Props) {
  const { me, isLoading } = useSession();

  if (me !== null) {
    return (
      <div className="flex flex-wrap gap-3">
        <Link href={`/${lang}/app/search`} className={buttonVariants({ size: "lg" })}>
          {text.cta}
        </Link>
      </div>
    );
  }

  // While we don't know yet, the logged-out buttons are drawn invisibly ("invisible" keeps their space),
  // so the page doesn't jump and a logged-in user doesn't see "Log in" flash by.
  return (
    <div className={cn("flex flex-wrap gap-3", isLoading && "invisible")}>
      <Link href={`/${lang}/login`} className={buttonVariants({ size: "lg" })}>
        {text.login}
      </Link>
      <Link href={`/${lang}/contact`} className={buttonVariants({ size: "lg", variant: "outline" })}>
        {text.requestAccess}
      </Link>
    </div>
  );
}
