"use client";

import Link from "next/link";
import { useSession } from "@/components/session-provider";
import { buttonVariants } from "@/components/ui/button";
import type { Dictionary } from "@/i18n/dictionaries";
import type { Locale } from "@/i18n/locales";
import { cn } from "@/lib/utils";

type Props = { lang: Locale; text: Dictionary["landing"] };

// The page's one orange button (the "brand" colour from globals.css), a little taller than the default.
const mainButton = cn(buttonVariants({ size: "lg" }), "h-10 px-4 bg-brand text-brand-foreground hover:bg-brand/90");

/**
 * The buttons at the top of the landing page. They depend on who is logged in, which only the
 * browser knows (it asks the API), so this is a client component inside the server-built page:
 * logged out: "Request test access" (the contact page) and a plain "Log in" link; logged in: "Go to the search".
 */
export function LandingActions({ lang, text }: Props) {
  const { me, isLoading } = useSession();

  if (me !== null) {
    return (
      <div className="flex flex-wrap items-center gap-5">
        <Link href={`/${lang}/app/search`} className={mainButton}>
          {text.cta}
        </Link>
      </div>
    );
  }

  // While we don't know yet, the logged-out buttons are drawn invisibly ("invisible" keeps their space),
  // so the page doesn't jump and a logged-in user doesn't see "Log in" flash by.
  return (
    <div className={cn("flex flex-wrap items-center gap-5", isLoading && "invisible")}>
      <Link href={`/${lang}/contact`} className={mainButton}>
        {text.requestAccess}
      </Link>
      <Link href={`/${lang}/login`} className="text-sm font-medium underline-offset-4 hover:underline">
        {text.login}
      </Link>
    </div>
  );
}
