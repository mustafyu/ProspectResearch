import { Suspense } from "react";
import Link from "next/link";
import { LanguageLinks } from "@/components/language-links";
import { LanguageSwitch } from "@/components/language-switch";
import { UserMenu } from "@/components/user-menu";
import type { Dictionary } from "@/i18n/dictionaries";
import type { Locale } from "@/i18n/locales";

type Props = { lang: Locale; dict: Dictionary };

/**
 * The menu at the top of every page. A server component: it gets its texts as props from the layout.
 * The login part on the right (log in / sign up, or search / log out) is UserMenu (user-menu.tsx).
 * Privacy is in the footer (site-footer.tsx) instead, to keep the menu short.
 */
export function SiteHeader({ lang, dict }: Props) {
  const linkClass = "text-muted-foreground hover:text-foreground";

  return (
    <header className="border-b">
      <div className="mx-auto flex w-full max-w-6xl flex-wrap items-center gap-x-6 gap-y-2 px-4 py-3">
        <Link href={`/${lang}`} className="font-semibold">
          {dict.site.name}
        </Link>

        {/* Pages for everyone. The logged-in links (like Search) are in UserMenu, on the right. */}
        <nav className="flex gap-4 text-sm">
          <Link href={`/${lang}/about`} className={linkClass}>
            {dict.nav.about}
          </Link>
          <Link href={`/${lang}/contact`} className={linkClass}>
            {dict.nav.contact}
          </Link>
          {/* What the free test version is (see app/[lang]/beta/page.tsx). */}
          <Link href={`/${lang}/beta`} className={linkClass}>
            {dict.beta.badge}
          </Link>
        </nav>

        <div className="ml-auto flex items-center gap-3">
          {/* The switch reads the current address. On pages whose address isn't known when the site is
              built (like a search's results), Next.js shows the fallback first: links to each language's
              front page. In the browser it's replaced by the real switch a moment later. */}
          <Suspense
            fallback={<LanguageLinks current={lang} label={dict.nav.language} hrefs={{ no: "/no", en: "/en" }} />}
          >
            <LanguageSwitch current={lang} label={dict.nav.language} />
          </Suspense>
          {/* Log in / Sign up, or the user's name + Log out (a client component: it reads the session). */}
          <UserMenu lang={lang} text={dict.nav} />
        </div>
      </div>
    </header>
  );
}
