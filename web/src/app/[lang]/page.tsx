import Link from "next/link";
import { LandingActions } from "@/components/landing-actions";
import { getPageTexts } from "@/i18n/dictionaries";

// The landing page (/no or /en): what the tool does and how it works, with a way in.
// A server component: no "use client", it just shows text, so it's built ahead of time.
// Only the buttons depend on who is logged in, so they're a small client component (LandingActions).
export default async function LandingPage({ params }: PageProps<"/[lang]">) {
  const { lang, dict } = await getPageTexts(params);
  const text = dict.landing;

  return (
    <main className="mx-auto grid w-full max-w-6xl gap-16 px-4 py-16">
      <section className="grid max-w-2xl gap-5">
        <h1 className="text-4xl font-semibold tracking-tight">{text.title}</h1>
        <p className="text-lg text-muted-foreground">{text.subtitle}</p>
        <LandingActions lang={lang} text={text} />
        {/* It's a free test version: say so up front, with a link to what that means. */}
        <p className="text-sm text-muted-foreground">
          {text.betaNote}{" "}
          <Link href={`/${lang}/beta`} className="underline">
            {text.betaLink}
          </Link>
        </p>
      </section>

      <section className="grid gap-6">
        <h2 className="text-xl font-semibold">{text.stepsTitle}</h2>
        <ol className="grid gap-4 sm:grid-cols-3">
          {text.steps.map((step) => (
            <li key={step.title} className="grid gap-2 rounded-xl border p-5">
              <h3 className="font-medium">{step.title}</h3>
              <p className="text-sm text-muted-foreground">{step.text}</p>
            </li>
          ))}
        </ol>
      </section>
    </main>
  );
}
