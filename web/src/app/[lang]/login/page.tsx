import { LoginForm } from "@/components/login-form";
import { getPageTexts } from "@/i18n/dictionaries";

// /no/login and /en/login: the login page. The form itself is a client component (login-form.tsx),
// because it reacts to typing and talks to the API from the browser.
export default async function LoginPage({ params }: PageProps<"/[lang]/login">) {
  const { lang, dict } = await getPageTexts(params);
  const text = dict.auth.login;

  return (
    <main className="mx-auto grid w-full max-w-sm gap-6 px-4 py-16">
      <h1 className="text-3xl font-semibold tracking-tight">{text.title}</h1>
      <LoginForm lang={lang} text={text} />
    </main>
  );
}
