import { getPageTexts } from "@/i18n/dictionaries";

// /no/about and /en/about. The text lives in no.json / en.json under "about".
export default async function AboutPage({ params }: PageProps<"/[lang]/about">) {
  const { dict } = await getPageTexts(params);
  const text = dict.about;

  return (
    <main className="mx-auto grid w-full max-w-2xl gap-5 px-4 py-16">
      <h1 className="text-3xl font-semibold tracking-tight">{text.title}</h1>
      {text.paragraphs.map((paragraph) => (
        <p key={paragraph} className="text-muted-foreground">
          {paragraph}
        </p>
      ))}
    </main>
  );
}
