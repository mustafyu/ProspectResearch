import { LoginForm } from "@/components/login-form";
import { getPageTexts } from "@/i18n/dictionaries";

// /no/login and /en/login: the login page. The form itself is a client component (login-form.tsx),
// because it reacts to typing and talks to the API from the browser.
export default async function LoginPage({ params }: PageProps<"/[lang]/login">) {
  const { lang, dict } = await getPageTexts(params);
  const text = dict.auth.login;

  return (
    // Left-aligned with the header like the other pages, in a narrow column that suits a short form.
    <main className="mx-auto w-full max-w-6xl px-4 py-16 sm:px-6 sm:py-20">
      <div className="grid max-w-sm gap-8">
        <h1 className="text-4xl leading-tight font-medium">{text.title}</h1>
        <LoginForm lang={lang} text={text} />
      </div>
    </main>
  );
}
