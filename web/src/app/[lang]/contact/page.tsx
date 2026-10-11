import { getPageTexts } from "@/i18n/dictionaries";

// /no/contact and /en/contact. Just an email address for now (no form, so no email service needed).
export default async function ContactPage({ params }: PageProps<"/[lang]/contact">) {
  const { dict } = await getPageTexts(params);
  const text = dict.contact;

  return (
    <main className="mx-auto grid w-full max-w-2xl gap-5 px-4 py-16">
      <h1 className="text-3xl font-semibold tracking-tight">{text.title}</h1>
      <p className="text-muted-foreground">{text.intro}</p>
      <p>
        {text.emailLabel}{" "}
        {/* "mailto:" opens the visitor's email program with the address filled in. */}
        <a href={`mailto:${text.email}`} className="font-medium underline">
          {text.email}
        </a>
      </p>
    </main>
  );
}
