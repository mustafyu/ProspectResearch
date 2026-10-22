import { getPageTexts } from "@/i18n/dictionaries";

// /no/beta and /en/beta: what the free test period means (cost, what's included, what to expect, feedback).
// The "Beta" badge in the menu, the front page and the footer link here. The texts are under "beta" in
// no.json / en.json; the feedback address is the contact page's email, so it only has to be changed in one place.
export default async function BetaPage({ params }: PageProps<"/[lang]/beta">) {
  const { dict } = await getPageTexts(params);
  const text = dict.beta;
  const email = dict.contact.email;

  // A "mailto:" link opens the visitor's email program, with our address and the subject already filled in.
  // encodeURIComponent makes the subject safe inside a web address (spaces, æøå).
  const feedbackLink = `mailto:${email}?subject=${encodeURIComponent(text.feedbackSubject)}`;

  return (
    <main className="mx-auto grid w-full max-w-2xl gap-6 px-4 py-16">
      <h1 className="text-3xl font-semibold tracking-tight">{text.title}</h1>
      <p className="text-lg text-muted-foreground">{text.intro}</p>

      {text.sections.map((section) => (
        <section key={section.heading} className="grid gap-2">
          <h2 className="font-semibold">{section.heading}</h2>
          <p className="text-muted-foreground">{section.text}</p>
        </section>
      ))}

      <section className="grid gap-2 rounded-xl border p-5">
        <h2 className="font-semibold">{text.feedbackTitle}</h2>
        <p className="text-muted-foreground">
          {text.feedbackText}{" "}
          <a href={feedbackLink} className="font-medium text-foreground underline">
            {email}
          </a>
          .
        </p>
      </section>
    </main>
  );
}
