import { Suspense } from "react";
import { SignupForm } from "@/components/signup-form";
import { getPageTexts, type SignupTexts } from "@/i18n/dictionaries";
import type { Locale } from "@/i18n/locales";

// /no/signup and /en/signup: create an account with an invite code.
// An invite link like /no/signup?code=K7QM-4XPA-9TRF fills in the code for the user.

type SearchParams = Promise<{ code?: string | string[] }>;

export default async function SignupPage({ params, searchParams }: PageProps<"/[lang]/signup">) {
  const { lang, dict } = await getPageTexts(params);
  const text = dict.auth.signup;

  return (
    // Left-aligned with the header like the other pages, in a narrow column that suits a short form.
    <main className="mx-auto w-full max-w-6xl px-4 py-16 sm:px-6 sm:py-20">
      <div className="grid max-w-sm gap-8">
        <header className="grid gap-3">
          <h1 className="text-4xl leading-tight font-medium">{text.title}</h1>
          <p className="text-muted-foreground">{text.intro}</p>
        </header>
        {/* "?code=..." is only known when someone opens the page, so it's read inside <Suspense>
            (a Next.js rule for request-time data). The heading above is ready immediately. */}
        <Suspense>
          <SignupFormWithCode lang={lang} text={text} searchParams={searchParams as SearchParams} />
        </Suspense>
      </div>
    </main>
  );
}

async function SignupFormWithCode({ lang, text, searchParams }: { lang: Locale; text: SignupTexts; searchParams: SearchParams }) {
  const { code } = await searchParams;
  // "?code=a&code=b" gives a list: just take the first one.
  const initialCode = Array.isArray(code) ? (code[0] ?? "") : (code ?? "");

  return <SignupForm lang={lang} text={text} initialCode={initialCode} />;
}
