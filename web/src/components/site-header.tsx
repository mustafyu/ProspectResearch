import Link from "next/link";
import { LanguageSwitch } from "@/components/language-switch";
import { buttonVariants } from "@/components/ui/button";
import type { Dictionary } from "@/i18n/dictionaries";
import type { Locale } from "@/i18n/locales";

type Props = { lang: Locale; dict: Dictionary };

/**
 * The menu at the top of every page. A server component: it gets its texts as props from the layout.
 * Log in / Sign up lead nowhere yet: those pages come with the login milestones (W2–W3).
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

        <nav className="flex gap-4 text-sm">
          {/* Open to everyone until login exists (W3). Then it moves to the logged-in menu. */}
          <Link href={`/${lang}/app/search`} className={linkClass}>
            {dict.nav.search}
          </Link>
          <Link href={`/${lang}/about`} className={linkClass}>
            {dict.nav.about}
          </Link>
          <Link href={`/${lang}/contact`} className={linkClass}>
            {dict.nav.contact}
          </Link>
        </nav>

        <div className="ml-auto flex items-center gap-3">
          <LanguageSwitch current={lang} label={dict.nav.language} />
          <Link href={`/${lang}/login`} className={buttonVariants({ variant: "ghost" })}>
            {dict.nav.login}
          </Link>
          <Link href={`/${lang}/signup`} className={buttonVariants()}>
            {dict.nav.signup}
          </Link>
        </div>
      </div>
    </header>
  );
}
