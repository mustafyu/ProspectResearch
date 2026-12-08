"use client";

import { useState } from "react";
import Link from "next/link";
import { useRouter } from "next/navigation";
import { ChevronDownIcon } from "lucide-react";
import { useSession } from "@/components/session-provider";
import { buttonVariants } from "@/components/ui/button";
import { DropdownMenu, DropdownMenuContent, DropdownMenuItem, DropdownMenuLinkItem, DropdownMenuTrigger } from "@/components/ui/dropdown-menu";
import type { Dictionary } from "@/i18n/dictionaries";
import type { Locale } from "@/i18n/locales";
import { logout } from "@/lib/api";

// "bar" = the computer menu's one line; "panel" = the phone menu (mobile-menu.tsx), one link under the other.
type Props = { lang: Locale; text: Dictionary["nav"]; variant?: "bar" | "panel" };

// Plain text links, like the rest of the menu (site-header.tsx); only "Sign up" is a button.
const linkClass = "text-muted-foreground hover:text-foreground";

/**
 * The account part of the menu. Nobody logged in: "Log in" + "Sign up".
 * Logged in: on computers the user's name with a small arrow, which opens a menu with "Settings" and
 * "Log out" (the usual account menu); in the phone menu those two as plain links under a thin line.
 * "Search" isn't here: it's a place in the app, not the account, so the header shows it by itself (SearchLink).
 */
export function UserMenu({ lang, text, variant = "bar" }: Props) {
  const { me, isLoading, setMe } = useSession();
  const router = useRouter();
  const [isLoggingOut, setIsLoggingOut] = useState(false);

  // While we don't know yet, show nothing, so the menu doesn't flash "Log in" for a logged-in user.
  if (isLoading) {
    return null;
  }

  if (me === null) {
    return (
      <div className="flex flex-wrap items-center gap-5">
        <Link href={`/${lang}/login`} className={linkClass}>
          {text.login}
        </Link>
        <Link href={`/${lang}/signup`} className={buttonVariants({ size: "lg" })}>
          {text.signup}
        </Link>
      </div>
    );
  }

  async function handleLogout() {
    setIsLoggingOut(true);
    try {
      await logout();
    } finally {
      // Even if the API couldn't be reached, forget the user on this page and go to the front page.
      setMe(null);
      setIsLoggingOut(false);
      router.push(`/${lang}`);
    }
  }

  if (variant === "panel") {
    // "justify-self-stretch": the line above goes across the whole panel, not just under the links.
    return (
      <div className="grid justify-items-start gap-4 justify-self-stretch border-t pt-4">
        <Link href={`/${lang}/app/settings`} className={linkClass}>
          {text.settings}
        </Link>
        {/* A real button (it does something, it doesn't go somewhere), drawn like the links. */}
        <button type="button" onClick={handleLogout} disabled={isLoggingOut} className={`${linkClass} disabled:opacity-50`}>
          {text.logout}
        </button>
      </div>
    );
  }

  return (
    <DropdownMenu>
      <DropdownMenuTrigger className="flex items-center gap-1 hover:text-muted-foreground">
        {me.name}
        <ChevronDownIcon aria-hidden="true" className="size-4 text-muted-foreground" />
      </DropdownMenuTrigger>
      {/* align="end": the menu's right edge lines up with the name, so it stays inside the page. */}
      <DropdownMenuContent align="end" className="min-w-40">
        <DropdownMenuLinkItem render={<Link href={`/${lang}/app/settings`} />}>{text.settings}</DropdownMenuLinkItem>
        <DropdownMenuItem onClick={handleLogout} disabled={isLoggingOut}>
          {text.logout}
        </DropdownMenuItem>
      </DropdownMenuContent>
    </DropdownMenu>
  );
}

/**
 * "Search": the main link once someone is logged in (only logged-in users can search), shown just before
 * the account menu on computers and at the top of the phone menu. Nothing while logged out.
 */
export function SearchLink({ lang, text, className }: { lang: Locale; text: string; className: string }) {
  const { me } = useSession();
  if (!me) return null;

  return (
    <Link href={`/${lang}/app/search`} className={className}>
      {text}
    </Link>
  );
}
