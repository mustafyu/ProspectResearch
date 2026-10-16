"use client";

import type { ReactNode } from "react";
import { ExternalLinkIcon } from "lucide-react";
import { ConfidenceBadge } from "@/components/confidence-badge";
import { Badge } from "@/components/ui/badge";
import { Separator } from "@/components/ui/separator";
import { Sheet, SheetContent, SheetDescription, SheetHeader, SheetTitle } from "@/components/ui/sheet";
import type { SearchTexts } from "@/i18n/dictionaries";
import { fill } from "@/i18n/fill";
import type { Locale } from "@/i18n/locales";
import type { Prospect } from "@/lib/api";
import { formatName, formatNok, formatPercent } from "@/lib/format";

type Props = {
  prospect: Prospect | null; // null = panel closed
  onClose: () => void;
  lang: Locale;
  text: SearchTexts["details"];
  confidenceText: SearchTexts["confidence"];
};

/** A side panel with everything about one company: the AI's reasons, contact info, key numbers and signals. */
export function ProspectDetails({ prospect, onClose, lang, text, confidenceText }: Props) {
  return (
    <Sheet open={prospect !== null} onOpenChange={(open) => !open && onClose()}>
      <SheetContent className="w-full overflow-y-auto sm:max-w-lg">
        {prospect && <DetailsBody prospect={prospect} lang={lang} text={text} confidenceText={confidenceText} />}
      </SheetContent>
    </Sheet>
  );
}

type BodyProps = Omit<Props, "prospect" | "onClose"> & { prospect: Prospect };

function DetailsBody({ prospect: p, lang, text, confidenceText }: BodyProps) {
  const accounts = p.accounts;

  // E.g. "10,1 mrd. kr (2025, +23% fra 2024)", or "Not registered".
  const revenue =
    accounts?.revenue == null
      ? text.notRegistered
      : accounts.growthPercent == null
        ? fill(text.amountInYear, { amount: formatNok(accounts.revenue, lang), year: accounts.year })
        : fill(text.amountWithGrowth, {
            amount: formatNok(accounts.revenue, lang),
            year: accounts.year,
            growth: formatPercent(accounts.growthPercent),
            previousYear: accounts.year - 1,
          });

  const profit =
    accounts?.profit == null
      ? text.notRegistered
      : fill(text.amountInYear, { amount: formatNok(accounts.profit, lang), year: accounts.year });

  const role = !p.contact.role
    ? "–"
    : p.contact.roleUpdatedYear
      ? fill(text.roleUpdated, { role: p.contact.role, year: p.contact.roleUpdatedYear })
      : p.contact.role;

  return (
    <>
      <SheetHeader>
        <SheetTitle className="pr-8">{formatName(p.name)}</SheetTitle>
        <SheetDescription>
          {text.orgNr} {p.orgNumber} · {formatName(p.municipality)} · {p.industryCode} {p.industryDescription}
        </SheetDescription>
        <div className="flex items-center gap-2 pt-1">
          <Badge variant="outline">{fill(text.rank, { rank: p.rank })}</Badge>
          <Badge variant="outline">{fill(text.score, { score: p.score })}</Badge>
          <ConfidenceBadge prospect={p} text={confidenceText} />
        </div>
      </SheetHeader>

      <div className="grid gap-6 px-4 pb-6">
        {p.reasons.length > 0 && (
          <Section title={text.whyTitle}>
            <ol className="grid list-decimal gap-3 pl-5">
              {p.reasons.map((reason) => (
                <li key={reason.text}>
                  {reason.text}
                  <div className="text-xs text-muted-foreground">
                    {fill(text.source, { sources: reason.sources.join(", ") })}
                  </div>
                </li>
              ))}
            </ol>
          </Section>
        )}

        <Section title={text.contactTitle}>
          <Facts
            rows={[
              [text.person, p.contact.name || text.notRegistered],
              [text.role, role],
              [
                text.email,
                p.contact.email ? (
                  <a href={`mailto:${p.contact.email}`} className="underline">
                    {p.contact.email}
                  </a>
                ) : (
                  text.notFound
                ),
              ],
              [
                text.website,
                p.links.website ? <ExternalLink href={p.links.website}>{p.contact.website}</ExternalLink> : text.notFound,
              ],
            ]}
          />
          <div className="flex flex-wrap gap-x-4 gap-y-1 pt-2 text-sm">
            <ExternalLink href={p.links.linkedIn}>{text.linkedIn}</ExternalLink>
            <ExternalLink href={p.links.brreg}>{text.brreg}</ExternalLink>
          </div>
        </Section>

        <Section title={text.companyTitle}>
          <Facts
            rows={[
              [text.employees, p.employeeCount || text.notRegistered],
              [text.founded, p.foundedYear ?? text.notRegistered],
              [text.address, p.address || text.notRegistered],
              [text.revenue, revenue],
              [text.profit, profit],
            ]}
          />
        </Section>

        <Section title={text.signalsTitle}>
          {/* The signal texts come from the C# API (English for now; milestone L1 looks at translating them). */}
          <ul className="grid gap-2">
            {p.signals.map((signal) => (
              <li key={signal.text} className="flex gap-3">
                <Badge variant={signal.points > 0 ? "secondary" : "destructive"} className="w-9 tabular-nums">
                  {signal.points > 0 ? `+${signal.points}` : signal.points}
                </Badge>
                <div>
                  {signal.text}
                  <div className="text-xs text-muted-foreground">{signal.source}</div>
                </div>
              </li>
            ))}
          </ul>
        </Section>
      </div>
    </>
  );
}

// ---- Small building blocks used above ----

function Section({ title, children }: { title: string; children: ReactNode }) {
  return (
    <section className="grid gap-3">
      <Separator />
      <h3 className="text-sm font-semibold">{title}</h3>
      {children}
    </section>
  );
}

// A two-column list of label → value.
function Facts({ rows }: { rows: [string, ReactNode][] }) {
  return (
    <dl className="grid grid-cols-[7rem_1fr] gap-x-4 gap-y-1.5 text-sm">
      {rows.map(([label, value]) => (
        <div key={label} className="contents">
          <dt className="text-muted-foreground">{label}</dt>
          <dd className="break-words">{value}</dd>
        </div>
      ))}
    </dl>
  );
}

// Opens in a new tab. "noopener noreferrer" stops the other site from controlling our page.
function ExternalLink({ href, children }: { href: string; children: ReactNode }) {
  return (
    <a href={href} target="_blank" rel="noopener noreferrer" className="inline-flex items-center gap-1 underline">
      {children}
      <ExternalLinkIcon className="size-3" />
    </a>
  );
}
