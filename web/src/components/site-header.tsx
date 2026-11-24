import { Suspense } from "react";
import Link from "next/link";
import { LanguageLinks } from "@/components/language-links";
import { LanguageSwitch } from "@/components/language-switch";
import { UserMenu } from "@/components/user-menu";
import type { Dictionary } from "@/i18n/dictionaries";
import type { Locale } from "@/i18n/locales";

type Props = { lang: Locale; dict: Dictionary };

/**
 * The menu at the top of every page: the name on the left; on the right the page links, the language
 * switch and the login part (UserMenu: log in / sign up, or search / the user's name / log out).
 * Quiet on purpose (see globals.css): small grey text links and one dark button, no icons.
 * A server component: it gets its texts as props from the layout. Privacy is in the footer instead.
 */
export function SiteHeader({ lang, dict }: Props) {
  const linkClass = "text-muted-foreground hover:text-foreground";

  return (
    <header className="border-b">
      <div className="mx-auto flex w-full max-w-6xl flex-wrap items-center gap-x-6 gap-y-3 px-4 py-4 sm:px-6">
        <Link href={`/${lang}`} className="font-semibold tracking-tight">
          {dict.site.name}
        </Link>

        <div className="ml-auto flex flex-wrap items-center gap-x-6 gap-y-3 text-sm">
          {/* Pages for everyone. "How it works" jumps to that part of the front page (id="steps"). */}
          <nav className="flex flex-wrap gap-x-5 gap-y-2">
            <Link href={`/${lang}#steps`} className={linkClass}>
              {dict.nav.howItWorks}
            </Link>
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

          {/* The switch reads the current address. On pages whose address isn't known when the site is
              built, Next.js shows the fallback first: links to each language's front page. In the browser
              it's replaced by the real switch a moment later. */}
          <Suspense
            fallback={<LanguageLinks current={lang} label={dict.nav.language} hrefs={{ no: "/no", en: "/en" }} />}
          >
            <LanguageSwitch current={lang} label={dict.nav.language} />
          </Suspense>

          {/* Log in / Sign up, or Search + the user's name + Log out (a client component: it reads the session). */}
          <div className="flex items-center gap-5">
            <UserMenu lang={lang} text={dict.nav} />
          </div>
        </div>
      </div>
    </header>
  );
}
