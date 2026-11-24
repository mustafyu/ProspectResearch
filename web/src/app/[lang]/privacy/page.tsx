import { TextPage, TextSection } from "@/components/text-page";
import { getPageTexts } from "@/i18n/dictionaries";

// /no/privacy and /en/privacy. Required by GDPR once the site has user accounts.
// The text is a first draft (see the notice at the top) and needs a legal review before launch.
export default async function PrivacyPage({ params }: PageProps<"/[lang]/privacy">) {
  const { dict } = await getPageTexts(params);
  const text = dict.privacy;

  return (
    <TextPage title={text.title}>
      {/* The draft notice as a quiet note with a line on its left, not a coloured alert box. */}
      <p className="border-l-2 border-brand pl-4 text-sm text-muted-foreground">{text.draftNotice}</p>
      {text.sections.map((section) => (
        <TextSection key={section.heading} heading={section.heading}>
          <p>{section.text}</p>
        </TextSection>
      ))}
    </TextPage>
  );
}
