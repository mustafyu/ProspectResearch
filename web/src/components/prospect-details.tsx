"use client";

import type { ReactNode } from "react";
import { ExternalLinkIcon } from "lucide-react";
import { ConfidenceBadge } from "@/components/confidence-badge";
import { Badge } from "@/components/ui/badge";
import { Separator } from "@/components/ui/separator";
import { Sheet, SheetContent, SheetDescription, SheetHeader, SheetTitle } from "@/components/ui/sheet";
import type { Prospect } from "@/lib/api";
import { formatName, formatNok, formatPercent } from "@/lib/format";

type Props = {
  prospect: Prospect | null; // null = panel closed
  onClose: () => void;
};

/** A side panel with everything about one company: the AI's reasons, contact info, key numbers and signals. */
export function ProspectDetails({ prospect, onClose }: Props) {
  return (
    <Sheet open={prospect !== null} onOpenChange={(open) => !open && onClose()}>
      <SheetContent className="w-full overflow-y-auto sm:max-w-lg">
        {prospect && <DetailsBody prospect={prospect} />}
      </SheetContent>
    </Sheet>
  );
}

function DetailsBody({ prospect: p }: { prospect: Prospect }) {
  const accounts = p.accounts;

  return (
    <>
      <SheetHeader>
        <SheetTitle className="pr-8">{formatName(p.name)}</SheetTitle>
        <SheetDescription>
          Org.nr {p.orgNumber} · {formatName(p.municipality)} · {p.industryCode} {p.industryDescription}
        </SheetDescription>
        <div className="flex items-center gap-2 pt-1">
          <Badge variant="outline">Rank #{p.rank}</Badge>
          <Badge variant="outline">Score {p.score}</Badge>
          <ConfidenceBadge prospect={p} />
        </div>
      </SheetHeader>

      <div className="grid gap-6 px-4 pb-6">
        {p.reasons.length > 0 && (
          <Section title="Why they're a good prospect (AI)">
            <ol className="grid list-decimal gap-3 pl-5">
              {p.reasons.map((reason) => (
                <li key={reason.text}>
                  {reason.text}
                  <div className="text-xs text-muted-foreground">Source: {reason.sources.join(", ")}</div>
                </li>
              ))}
            </ol>
          </Section>
        )}

        <Section title="Contact">
          <Facts
            rows={[
              ["Person", p.contact.name || "Not registered"],
              [
                "Role",
                p.contact.role
                  ? `${p.contact.role}${p.contact.roleUpdatedYear ? ` (Brønnøysund, updated ${p.contact.roleUpdatedYear})` : ""}`
                  : "–",
              ],
              ["Email", p.contact.email ? <a href={`mailto:${p.contact.email}`} className="underline">{p.contact.email}</a> : "Not found"],
              [
                "Website",
                p.links.website ? (
                  <ExternalLink href={p.links.website}>{p.contact.website}</ExternalLink>
                ) : (
                  "Not found"
                ),
              ],
            ]}
          />
          <div className="flex flex-wrap gap-x-4 gap-y-1 pt-2 text-sm">
            <ExternalLink href={p.links.linkedIn}>Search on LinkedIn</ExternalLink>
            <ExternalLink href={p.links.brreg}>Brønnøysund page</ExternalLink>
          </div>
        </Section>

        <Section title="Company">
          <Facts
            rows={[
              ["Employees", p.employeeCount || "Not registered"],
              ["Founded", p.foundedYear ?? "Not registered"],
              ["Address", p.address || "Not registered"],
              [
                "Revenue",
                accounts?.revenue != null
                  ? `${formatNok(accounts.revenue)} (${accounts.year}${accounts.growthPercent != null ? `, ${formatPercent(accounts.growthPercent)} from ${accounts.year - 1}` : ""})`
                  : "Not registered",
              ],
              ["Profit", accounts?.profit != null ? `${formatNok(accounts.profit)} (${accounts.year})` : "Not registered"],
            ]}
          />
        </Section>

        <Section title="Signals (our rules)">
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
