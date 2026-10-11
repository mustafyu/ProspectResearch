import { Alert, AlertDescription } from "@/components/ui/alert";
import { getPageTexts } from "@/i18n/dictionaries";

// /no/privacy and /en/privacy. Required by GDPR once the site has user accounts.
// The text is a first draft (see the notice at the top) and needs a legal review before launch.
export default async function PrivacyPage({ params }: PageProps<"/[lang]/privacy">) {
  const { dict } = await getPageTexts(params);
  const text = dict.privacy;

  return (
    <main className="mx-auto grid w-full max-w-2xl gap-6 px-4 py-16">
      <h1 className="text-3xl font-semibold tracking-tight">{text.title}</h1>
      <Alert>
        <AlertDescription>{text.draftNotice}</AlertDescription>
      </Alert>
      {text.sections.map((section) => (
        <section key={section.heading} className="grid gap-2">
          <h2 className="font-semibold">{section.heading}</h2>
          <p className="text-muted-foreground">{section.text}</p>
        </section>
      ))}
    </main>
  );
}
