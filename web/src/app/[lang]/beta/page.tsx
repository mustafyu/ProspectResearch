import { TextPage, TextSection } from "@/components/text-page";
import { getPageTexts } from "@/i18n/dictionaries";

// /no/beta and /en/beta: what the free test period means (cost, what's included, what to expect, feedback).
// The "Beta" link in the menu, the front page and the footer link here. The texts are under "beta" in
// no.json / en.json; the feedback address is the contact page's email, so it only has to be changed in one place.
export default async function BetaPage({ params }: PageProps<"/[lang]/beta">) {
  const { dict } = await getPageTexts(params);
  const text = dict.beta;
  const email = dict.contact.email;

  // A "mailto:" link opens the visitor's email program, with our address and the subject already filled in.
  // encodeURIComponent makes the subject safe inside a web address (spaces, æøå).
  const feedbackLink = `mailto:${email}?subject=${encodeURIComponent(text.feedbackSubject)}`;

  return (
    <TextPage title={text.title} intro={text.intro}>
      {text.sections.map((section) => (
        <TextSection key={section.heading} heading={section.heading}>
          <p>{section.text}</p>
        </TextSection>
      ))}
      <TextSection heading={text.feedbackTitle}>
        <p>
          {text.feedbackText}{" "}
          <a href={feedbackLink} className="break-all text-foreground underline underline-offset-4">
            {email}
          </a>
          .
        </p>
      </TextSection>
    </TextPage>
  );
}
