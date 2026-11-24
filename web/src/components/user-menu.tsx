"use client";

import { useState } from "react";
import Link from "next/link";
import { useRouter } from "next/navigation";
import { useSession } from "@/components/session-provider";
import { buttonVariants } from "@/components/ui/button";
import type { Dictionary } from "@/i18n/dictionaries";
import type { Locale } from "@/i18n/locales";
import { logout } from "@/lib/api";

type Props = { lang: Locale; text: Dictionary["nav"] };

// Plain text links, like the rest of the menu (site-header.tsx); only "Sign up" is a button.
const linkClass = "text-muted-foreground hover:text-foreground";

/**
 * The right side of the menu: "Log in" + "Sign up" when nobody is logged in,
 * or the logged-in link ("Search"), the user's name (a link to the settings page)
 * and "Log out" when someone is.
 */
export function UserMenu({ lang, text }: Props) {
  const { me, isLoading, setMe } = useSession();
  const router = useRouter();
  const [isLoggingOut, setIsLoggingOut] = useState(false);

  // While we don't know yet, show nothing, so the menu doesn't flash "Log in" for a logged-in user.
  if (isLoading) {
    return null;
  }

  if (me === null) {
    return (
      <>
        <Link href={`/${lang}/login`} className={linkClass}>
          {text.login}
        </Link>
        <Link href={`/${lang}/signup`} className={buttonVariants({ size: "lg" })}>
          {text.signup}
        </Link>
      </>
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

  return (
    <>
      {/* Only logged-in users can search, so this link is only shown to them. */}
      <Link href={`/${lang}/app/search`} className={linkClass}>
        {text.search}
      </Link>
      {/* The user's name is the link to their settings (change password, delete account). */}
      <Link href={`/${lang}/app/settings`} title={text.settings} className="underline-offset-4 hover:underline">
        {me.name}
      </Link>
      {/* A real button (it does something, it doesn't go somewhere), drawn like the links. */}
      <button type="button" onClick={handleLogout} disabled={isLoggingOut} className={`${linkClass} disabled:opacity-50`}>
        {text.logout}
      </button>
    </>
  );
}
