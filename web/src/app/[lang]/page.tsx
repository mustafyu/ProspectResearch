import Link from "next/link";
import { LandingActions } from "@/components/landing-actions";
import { getPageTexts } from "@/i18n/dictionaries";
import { fill } from "@/i18n/fill";
import { intlLocales } from "@/i18n/locales";
import { formatName, formatNok } from "@/lib/format";
import { landingExamples } from "@/lib/landing-examples";

// The landing page (/no or /en), for rental firms and suppliers to construction. Sections, top to bottom:
// what it is (with the way in), the public sources, three real examples (dark band), how it works,
// the free test period, and who's behind it (dark band). Plain and editorial on purpose (see the comment
// in globals.css): left-aligned text, thin lines instead of cards, one orange button, no icons.
// A server component: it only shows text, so it's built ahead of time. Only the buttons depend on who
// is logged in, so they're a small client component (LandingActions).

// The same width and side margins for every section, so their left edges line up.
const container = "mx-auto w-full max-w-6xl px-4 sm:px-6";

export default async function LandingPage({ params }: PageProps<"/[lang]">) {
  const { lang, dict } = await getPageTexts(params);
  const text = dict.landing;
  // "5. okt. 2026" / "5 Oct 2026". UTC, because the dates are plain days (no time of day).
  const day = new Intl.DateTimeFormat(intlLocales[lang], { day: "numeric", month: "short", year: "numeric", timeZone: "UTC" });

  return (
    <main className="flex-1">
      {/* What it is, and the way in. */}
      <section className={`${container} py-20 sm:py-28`}>
        <div className="grid max-w-2xl gap-6">
          <p className="text-sm text-muted-foreground">{text.eyebrow}</p>
          <h1 className="text-4xl leading-[1.1] font-medium sm:text-5xl">{text.title}</h1>
          <p className="max-w-xl text-lg text-muted-foreground">{text.subtitle}</p>
          <LandingActions lang={lang} text={text} />
          {/* It's a free test version: say so up front, with a link to what that means. */}
          <p className="text-sm text-muted-foreground">
            {text.accessNote}{" "}
            <Link href={`/${lang}/beta`} className="underline underline-offset-4">
              {text.betaLink}
            </Link>
          </p>
        </div>
      </section>

      {/* Where the data comes from. */}
      <section className="border-y bg-muted">
        <div className={`${container} flex flex-wrap gap-x-6 gap-y-2 py-4 text-sm`}>
          <span className="text-muted-foreground">{text.sourcesLabel}</span>
          {text.sources.map((source) => (
            <span key={source}>{source}</span>
          ))}
        </div>
      </section>

      {/* Three real contract wins (src/lib/landing-examples.ts), each linking to its public notice. */}
      <section className="bg-ink text-ink-foreground">
        <div className={`${container} py-20`}>
          <div className="flex flex-wrap items-baseline justify-between gap-2">
            <h2 className="text-2xl font-medium sm:text-3xl">{text.examplesTitle}</h2>
            <p className="text-sm text-ink-muted">{text.examplesNote}</p>
          </div>
          <ul className="mt-10 border-t border-ink-border">
            {landingExamples.map((example) => (
              <li
                key={example.url}
                className="grid gap-3 border-b border-ink-border py-6 sm:grid-cols-[1fr_14rem] sm:items-baseline sm:gap-8"
              >
                <div className="grid gap-1">
                  <p className="text-lg font-medium">{formatName(example.company)}</p>
                  <p className="text-ink-muted">{fill(text.exampleWon, { title: example.title, buyer: example.buyer })}</p>
                </div>
                <div className="grid gap-1 sm:text-right">
                  {/* No "tabular-nums" here: in this typeface it also widens "," and ".", so "76,7 mill. kr"
                      read as "76 , 7 mill . kr". */}
                  <p className="text-2xl">{formatNok(example.valueNok, lang)}</p>
                  <a
                    href={example.url}
                    target="_blank"
                    rel="noreferrer"
                    className="text-xs text-ink-muted underline underline-offset-4 hover:text-ink-foreground"
                  >
                    {example.source} · {day.format(new Date(example.publishedOn))}
                  </a>
                </div>
              </li>
            ))}
          </ul>
          <p className="mt-6 text-sm text-ink-muted">{text.examplesFooter}</p>
        </div>
      </section>

      {/* How it works: three steps, each under a thin line, numbered in the accent colour. */}
      <section id="steps" className={`${container} scroll-mt-6 py-20`}>
        <h2 className="text-2xl font-medium sm:text-3xl">{text.stepsTitle}</h2>
        <ol className="mt-10 grid gap-10 sm:grid-cols-3 sm:gap-8">
          {text.steps.map((step, index) => (
            <li key={step.title} className="grid content-start gap-2 border-t border-foreground/40 pt-4">
              <span className="text-xs font-medium text-brand tabular-nums">{String(index + 1).padStart(2, "0")}</span>
              <h3 className="font-medium">{step.title}</h3>
              <p className="text-sm text-muted-foreground">{step.text}</p>
            </li>
          ))}
        </ol>
      </section>

      {/* The free test period (no prices yet: decided 2026-10-21). */}
      <section className="border-t">
        <div className={`${container} grid gap-4 py-20 sm:grid-cols-[1fr_2fr] sm:gap-8`}>
          <h2 className="text-2xl font-medium sm:text-3xl">{text.testTitle}</h2>
          <div className="grid max-w-xl content-start gap-3">
            <p className="text-muted-foreground">{text.testText}</p>
            <Link href={`/${lang}/beta`} className="text-sm font-medium underline underline-offset-4">
              {text.testLink}
            </Link>
          </div>
        </div>
      </section>

      {/* Who's behind it, and how to reach them (the contact address from the contact page's texts). */}
      <section className="bg-ink text-ink-foreground">
        <div className={`${container} grid gap-10 py-20 sm:grid-cols-[3fr_2fr] sm:items-end sm:gap-16`}>
          <div className="grid max-w-xl gap-4">
            <p className="text-sm text-ink-muted">{text.aboutEyebrow}</p>
            <h2 className="text-3xl leading-tight font-medium sm:text-4xl">{text.aboutTitle}</h2>
            <p className="text-ink-muted">{text.aboutText}</p>
          </div>
          <div className="grid gap-2">
            <p className="text-sm font-medium">{text.contactLabel}</p>
            {/* "break-all": a long address may break anywhere rather than stick out on a phone. */}
            <a href={`mailto:${dict.contact.email}`} className="text-xl break-all underline-offset-4 hover:underline">
              {dict.contact.email}
            </a>
            {/* "tel:" lets a phone call the number when tapped; the address has no spaces. */}
            <p className="text-sm text-ink-muted">
              {text.phone}{" "}
              <a href={`tel:${dict.contact.phone.replaceAll(" ", "")}`} className="text-ink-foreground underline-offset-4 hover:underline">
                {dict.contact.phone}
              </a>
            </p>
          </div>
        </div>
      </section>
    </main>
  );
}
