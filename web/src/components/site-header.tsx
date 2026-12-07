import { Suspense } from "react";
import Link from "next/link";
import { LanguageLinks } from "@/components/language-links";
import { LanguageSwitch } from "@/components/language-switch";
import { Logo } from "@/components/logo";
import { MobileMenu } from "@/components/mobile-menu";
import { UserMenu } from "@/components/user-menu";
import type { Dictionary } from "@/i18n/dictionaries";
import type { Locale } from "@/i18n/locales";

type Props = { lang: Locale; dict: Dictionary };

const linkClass = "text-muted-foreground hover:text-foreground";

/**
 * The menu at the top of every page: the logo and name on the left; on the right the page links, the
 * language switch and the login part (UserMenu: log in / sign up, or search / the user's name / log out).
 * Quiet on purpose (see globals.css): small grey text links and one dark button.
 * On computers ("lg" and wider) it's all on one line. Narrower screens would wrap it over three lines, so
 * they get a "Meny" button that opens the same links in a panel (MobileMenu).
 * A server component: it gets its texts as props from the layout. Privacy is in the footer instead.
 */
export function SiteHeader({ lang, dict }: Props) {
  return (
    <header className="border-b">
      <div className="mx-auto flex w-full max-w-6xl flex-wrap items-center gap-x-6 gap-y-3 px-4 py-4 sm:px-6">
        <Link href={`/${lang}`} className="flex items-center gap-2 font-semibold tracking-tight">
          <Logo className="h-6 w-auto" />
          {dict.site.name}
        </Link>

        {/* Computers: everything on one line. */}
        <div className="ml-auto hidden flex-wrap items-center gap-x-6 gap-y-3 text-sm lg:flex">
          <PageLinks lang={lang} dict={dict} className="flex flex-wrap gap-x-5 gap-y-2" />
          <Language lang={lang} dict={dict} />
          <div className="flex items-center gap-5">
            <UserMenu lang={lang} text={dict.nav} />
          </div>
        </div>

        {/* Phones and small tablets: "Meny" opens the same links, one under the other, in bigger text for
            fingers. "contents" lets the button and its panel take part in the top bar's layout. */}
        <div className="contents lg:hidden">
          <MobileMenu openLabel={dict.nav.menu} closeLabel={dict.nav.closeMenu}>
            <PageLinks lang={lang} dict={dict} className="grid gap-4" />
            <Language lang={lang} dict={dict} />
            <div className="flex flex-wrap items-center gap-5">
              <UserMenu lang={lang} text={dict.nav} />
            </div>
          </MobileMenu>
        </div>
      </div>
    </header>
  );
}

// The pages for everyone. "How it works" jumps to that part of the front page (id="steps").
function PageLinks({ lang, dict, className }: Props & { className: string }) {
  return (
    <nav className={className}>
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
  );
}

// "NO | EN". The switch reads the current address. On pages whose address isn't known when the site is
// built, Next.js shows the fallback first: links to each language's front page. In the browser it's
// replaced by the real switch a moment later.
function Language({ lang, dict }: Props) {
  return (
    <Suspense fallback={<LanguageLinks current={lang} label={dict.nav.language} hrefs={{ no: "/no", en: "/en" }} />}>
      <LanguageSwitch current={lang} label={dict.nav.language} />
    </Suspense>
  );
}
