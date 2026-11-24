import { ChangePasswordForm } from "@/components/change-password-form";
import { DeleteAccountForm } from "@/components/delete-account-form";
import { getPageTexts } from "@/i18n/dictionaries";

// /no/app/settings: the logged-in user's settings: change password, and delete the account (GDPR).
// The menu links here from the user's name. The page itself is built ahead of time;
// the two forms are client components, because they talk to the API with the user's login cookie.
// Laid out like the search form: each part is a row under a thin line, its title on the left.
export default async function SettingsPage({ params }: PageProps<"/[lang]/app/settings">) {
  const { lang, dict } = await getPageTexts(params);
  const text = dict.settings;

  return (
    <main className="mx-auto grid w-full max-w-6xl gap-10 px-4 py-12 sm:px-6">
      <header className="grid max-w-2xl gap-2">
        <h1 className="text-3xl font-medium">{text.title}</h1>
        <p className="text-muted-foreground">{text.subtitle}</p>
      </header>

      <div className="border-b">
        <section className="grid gap-4 border-t py-6 md:grid-cols-[14rem_1fr] md:gap-8">
          <h2 className="text-sm font-medium">{text.password.title}</h2>
          <div className="max-w-sm">
            <ChangePasswordForm text={text.password} />
          </div>
        </section>

        <section className="grid gap-4 border-t py-6 md:grid-cols-[14rem_1fr] md:gap-8">
          <h2 className="text-sm font-medium">{text.delete.title}</h2>
          <div className="grid max-w-sm gap-4">
            <p className="text-sm text-muted-foreground">{text.delete.text}</p>
            <DeleteAccountForm lang={lang} text={text.delete} />
          </div>
        </section>
      </div>
    </main>
  );
}
