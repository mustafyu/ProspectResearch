"use client";

import { useState } from "react";
import Link from "next/link";
import { useRouter } from "next/navigation";
import { useSession } from "@/components/session-provider";
import { Button, buttonVariants } from "@/components/ui/button";
import type { Dictionary } from "@/i18n/dictionaries";
import type { Locale } from "@/i18n/locales";
import { logout } from "@/lib/api";

type Props = { lang: Locale; text: Dictionary["nav"] };

/**
 * The right side of the menu: "Log in" + "Sign up" when nobody is logged in,
 * or the logged-in links ("Search", "My searches"), the user's name (a link to the settings page)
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
        <Link href={`/${lang}/login`} className={buttonVariants({ variant: "ghost" })}>
          {text.login}
        </Link>
        <Link href={`/${lang}/signup`} className={buttonVariants()}>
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
      {/* Only logged-in users can search, so these links are only shown to them. */}
      <Link href={`/${lang}/app/search`} className={buttonVariants({ variant: "ghost" })}>
        {text.search}
      </Link>
      <Link href={`/${lang}/app/searches`} className={buttonVariants({ variant: "ghost" })}>
        {text.mySearches}
      </Link>
      {/* The user's name is the link to their settings (change password, delete account). */}
      <Link href={`/${lang}/app/settings`} title={text.settings} className="text-sm underline-offset-4 hover:underline">
        {me.name}
      </Link>
      <Button variant="ghost" onClick={handleLogout} disabled={isLoggingOut}>
        {text.logout}
      </Button>
    </>
  );
}
