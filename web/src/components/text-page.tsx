import type { ReactNode } from "react";

// The shared layout of the plain text pages (about, contact, beta, privacy), and the contact lines they
// share, in the site's editorial style (see globals.css): left-aligned with the header and the front page,
// one readable column, and sections separated by thin lines instead of boxes. Server components: they only
// lay out what the page gives them.

/** A text page: the big heading, an optional lead paragraph, then the page's own content. */
export function TextPage({ title, intro, children }: { title: string; intro?: string; children: ReactNode }) {
  return (
    <main className="mx-auto w-full max-w-6xl px-4 py-16 sm:px-6 sm:py-20">
      <div className="grid max-w-2xl gap-8">
        <header className="grid gap-4">
          <h1 className="text-4xl leading-tight font-medium">{title}</h1>
          {intro && <p className="text-lg text-muted-foreground">{intro}</p>}
        </header>
        {children}
      </div>
    </main>
  );
}

/** One part of a text page: a thin line, a small heading, then its text. */
export function TextSection({ heading, children }: { heading: string; children: ReactNode }) {
  return (
    <section className="grid gap-2 border-t pt-5">
      <h2 className="font-medium">{heading}</h2>
      <div className="text-muted-foreground">{children}</div>
    </section>
  );
}

/** The e-mail address and phone number as links ("mailto:" opens the mail program, "tel:" calls on a phone). */
export function ContactLines(props: { email: string; phone: string; emailLabel: string; phoneLabel: string }) {
  return (
    <dl className="grid grid-cols-[6rem_1fr] gap-y-1">
      <dt>{props.emailLabel}</dt>
      <dd className="break-all">
        <a href={`mailto:${props.email}`} className="text-foreground underline underline-offset-4">
          {props.email}
        </a>
      </dd>
      <dt>{props.phoneLabel}</dt>
      <dd>
        <a href={`tel:${props.phone.replaceAll(" ", "")}`} className="text-foreground underline underline-offset-4">
          {props.phone}
        </a>
      </dd>
    </dl>
  );
}
