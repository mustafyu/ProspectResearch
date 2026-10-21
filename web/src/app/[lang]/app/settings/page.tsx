import { ChangePasswordForm } from "@/components/change-password-form";
import { DeleteAccountForm } from "@/components/delete-account-form";
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from "@/components/ui/card";
import { getPageTexts } from "@/i18n/dictionaries";

// /no/app/settings: the logged-in user's settings: change password, and delete the account (GDPR).
// The menu links here from the user's name. The page itself is built ahead of time;
// the two forms are client components, because they talk to the API with the user's login cookie.
export default async function SettingsPage({ params }: PageProps<"/[lang]/app/settings">) {
  const { lang, dict } = await getPageTexts(params);
  const text = dict.settings;

  return (
    <main className="mx-auto grid w-full max-w-2xl gap-8 px-4 py-10">
      <header className="grid gap-1">
        <h1 className="text-2xl font-semibold tracking-tight">{text.title}</h1>
        <p className="text-muted-foreground">{text.subtitle}</p>
      </header>

      <Card>
        <CardHeader>
          <CardTitle>{text.password.title}</CardTitle>
        </CardHeader>
        <CardContent>
          <ChangePasswordForm text={text.password} />
        </CardContent>
      </Card>

      <Card>
        <CardHeader>
          <CardTitle>{text.delete.title}</CardTitle>
          <CardDescription>{text.delete.text}</CardDescription>
        </CardHeader>
        <CardContent>
          <DeleteAccountForm lang={lang} text={text.delete} />
        </CardContent>
      </Card>
    </main>
  );
}
