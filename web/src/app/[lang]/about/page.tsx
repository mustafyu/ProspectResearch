import { ContactLines, TextPage, TextSection } from "@/components/text-page";
import { getPageTexts } from "@/i18n/dictionaries";

// /no/about and /en/about: who is behind the service and why. The text lives in no.json / en.json under
// "about"; the contact details come from the contact page's texts, so they only have to be changed in one place.
export default async function AboutPage({ params }: PageProps<"/[lang]/about">) {
  const { dict } = await getPageTexts(params);
  const text = dict.about;
  const contact = dict.contact;

  return (
    <TextPage title={text.title}>
      <div className="grid gap-4">
        {text.paragraphs.map((paragraph) => (
          <p key={paragraph} className="text-muted-foreground first:text-lg first:text-foreground">
            {paragraph}
          </p>
        ))}
      </div>
      <TextSection heading={text.contactTitle}>
        <ContactLines email={contact.email} phone={contact.phone} emailLabel={contact.emailLabel} phoneLabel={contact.phoneLabel} />
      </TextSection>
    </TextPage>
  );
}
