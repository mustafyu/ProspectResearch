import { ContactLines, TextPage } from "@/components/text-page";
import { getPageTexts } from "@/i18n/dictionaries";

// /no/contact and /en/contact: an e-mail address and a phone number (no form, so no e-mail service needed).
export default async function ContactPage({ params }: PageProps<"/[lang]/contact">) {
  const { dict } = await getPageTexts(params);
  const text = dict.contact;

  return (
    <TextPage title={text.title} intro={text.intro}>
      <div className="border-t pt-5 text-lg">
        <ContactLines email={text.email} phone={text.phone} emailLabel={text.emailLabel} phoneLabel={text.phoneLabel} />
      </div>
    </TextPage>
  );
}
