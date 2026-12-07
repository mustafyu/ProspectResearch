"use client";

import { useState } from "react";
import type { ReactNode } from "react";
import { CollectionStatus } from "@/components/collection-status";
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from "@/components/ui/table";
import type { LeadTexts } from "@/i18n/dictionaries";
import { fill } from "@/i18n/fill";
import { intlLocales, type Locale } from "@/i18n/locales";
import type { Lead, LeadEvent, LeadSearchResponse, RiskLevel, Work } from "@/lib/api";
import { formatName, formatNok } from "@/lib/format";
import { cn } from "@/lib/utils";

type Props = { result: LeadSearchResponse; lang: Locale; text: LeadTexts };

// The filter chips above the list: everything, or one group. "other" = job ads, new companies, new leaders
// (and approved projects, later).
type Group = "all" | "contractWon" | "openTender" | "other";
const groups: Group[] = ["all", "contractWon", "openTender", "other"];

function groupOf(lead: Lead): Group {
  return lead.category === "contractWon" || lead.category === "openTender" ? lead.category : "other";
}

/**
 * The results of the new search ("Søkeresultat v2", PRODUCT_DIRECTION.md): one straight list in the order the
 * API sends (by timing), with four columns: Firma / prosjekt · Hva skjedde · Hvor · Status (on phones, one
 * block per lead with the same facts, see LeadTable). Every fact shows
 * its source; the status is a fact with a date, never an instruction. Above the list, filter chips show one
 * group at a time ("Alle" by default; the order stays the same). Under the list: what the filter hid,
 * and "Vis skjulte" to check the tenders and contracts hidden for their kind of work (each with why).
 * The side panel with all details comes later (U3).
 * Styled like the rest of the site (globals.css): the filter as plain tabs, a strong line under the column
 * names, small square tags instead of round badges.
 */
export function LeadList({ result, lang, text }: Props) {
  const [showHidden, setShowHidden] = useState(false);
  const [group, setGroup] = useState<Group>("all");

  const count = (g: Group) => (g === "all" ? result.leads.length : result.leads.filter((lead) => groupOf(lead) === g).length);
  const shown = group === "all" ? result.leads : result.leads.filter((lead) => groupOf(lead) === group);

  // "14. nov." (Norwegian) or "14 Nov" (English). The API sends days as "2026-11-14".
  const day = (iso: string) =>
    new Intl.DateTimeFormat(intlLocales[lang], { day: "numeric", month: "short" }).format(new Date(`${iso}T12:00:00`));

  return (
    <section className="grid gap-6">
      <div className="grid gap-1">
        <h2 className="text-xl font-medium tabular-nums">{fill(text.resultCount, { count: result.leads.length })}</h2>
        {result.depots.map((depot) => (
          <p key={depot.name} className="text-sm text-muted-foreground">
            {fill(text.depotFound, { name: depot.name, municipality: depot.municipality })}
          </p>
        ))}
        <CollectionStatus runs={result.collection} lang={lang} text={text.collection} />
      </div>

      {result.leads.length > 0 && (
        // Plain tabs: the chosen one is dark and underlined. aria-pressed tells screen readers which is on.
        <div role="group" aria-label={text.filter.label} className="flex flex-wrap gap-x-6 gap-y-2 border-b text-sm">
          {/* "Andre signaler" only when there are any: job ads etc. are off unless the setup switches them on. */}
          {groups.filter((g) => g !== "other" || count("other") > 0).map((g) => (
            <button
              key={g}
              type="button"
              aria-pressed={group === g}
              onClick={() => setGroup(g)}
              className={cn(
                "-mb-px border-b-2 pb-2 tabular-nums",
                group === g ? "border-foreground font-medium" : "border-transparent text-muted-foreground hover:text-foreground",
              )}
            >
              {fill(text.filter[g], { count: count(g) })}
            </button>
          ))}
        </div>
      )}

      {result.leads.length === 0 ? (
        <p className="text-muted-foreground">{text.empty}</p>
      ) : shown.length === 0 ? (
        <p className="text-muted-foreground">{text.filter.emptyGroup}</p>
      ) : (
        <LeadTable leads={shown} day={day} lang={lang} text={text} />
      )}

      {result.hidden.length > 0 && (
        <div className="grid gap-1 border-t pt-4 text-sm text-muted-foreground">
          <h3 className="font-medium text-foreground">{text.hiddenTitle}</h3>
          <ul className="list-inside list-disc">
            {result.hidden.map((h) => (
              <li key={h.reason}>{fill(text.hidden[h.reason], { events: h.events, companies: h.companies })}</li>
            ))}
          </ul>
          {result.hiddenLeads.length > 0 && (
            <button
              type="button"
              className="mt-1 w-fit text-foreground underline underline-offset-4"
              onClick={() => setShowHidden(!showHidden)}
            >
              {showHidden ? text.work.hideHidden : fill(text.work.showHidden, { count: result.hiddenLeads.length })}
            </button>
          )}
        </div>
      )}

      {showHidden && result.hiddenLeads.length > 0 && (
        <div className="grid gap-2">
          <h3 className="font-medium">{text.work.hiddenListTitle}</h3>
          <LeadTable leads={result.hiddenLeads} day={day} lang={lang} text={text} showWhyHidden />
        </div>
      )}
    </section>
  );
}

type TableProps = { leads: Lead[]; day: (iso: string) => string; lang: Locale; text: LeadTexts; showWhyHidden?: boolean };

const headClass = "px-3 text-xs font-normal text-muted-foreground first:pl-0";
// More room per row than the default table, and the first column flush with the page's left edge.
const cellClass = "px-3 py-4 first:pl-0";

// A stable React key for a lead (the same lead can't appear twice in one list).
const leadKey = (lead: Lead) => `${lead.category}-${lead.orgNumber ?? lead.name}-${lead.events[0].sources[0]?.url}`;

// The leads, and the hidden ones: a four-column table on computers ("md" and wider); on phones, where four
// columns would scroll sideways, one block per lead with the same facts under each other (LeadCard).
function LeadTable({ leads, day, lang, text, showWhyHidden = false }: TableProps) {
  return (
    <>
      <ul className="border-t border-foreground/40 md:hidden">
        {leads.map((lead) => (
          <LeadCard key={leadKey(lead)} lead={lead} day={day} lang={lang} text={text} showWhyHidden={showWhyHidden} />
        ))}
      </ul>

      <div className="hidden md:block">
        <Table>
          <TableHeader>
            {/* Quiet column names over a strong line. */}
            <TableRow className="border-foreground/40 hover:bg-transparent">
              <TableHead className={headClass}>{text.columns.name}</TableHead>
              <TableHead className={headClass}>{text.columns.what}</TableHead>
              <TableHead className={headClass}>{text.columns.where}</TableHead>
              <TableHead className={headClass}>{text.columns.status}</TableHead>
            </TableRow>
          </TableHeader>
          <TableBody>
            {leads.map((lead) => (
              <LeadRow key={leadKey(lead)} lead={lead} day={day} lang={lang} text={text} showWhyHidden={showWhyHidden} />
            ))}
          </TableBody>
        </Table>
      </div>
    </>
  );
}

type RowProps = { lead: Lead; day: (iso: string) => string; lang: Locale; text: LeadTexts; showWhyHidden: boolean };

// One lead as a table row (computers).
function LeadRow({ lead, day, lang, text, showWhyHidden }: RowProps) {
  const main = lead.events[0];
  return (
    <TableRow className="align-top hover:bg-muted/40">
      <TableCell className={cn(cellClass, "max-w-md whitespace-normal")}>
        <LeadSummary lead={lead} lang={lang} text={text} showWhyHidden={showWhyHidden} />
      </TableCell>
      <TableCell className={cellClass}>{text.types[main.type]}</TableCell>
      <TableCell className={cn(cellClass, "whitespace-normal")}>
        <Place event={main} text={text} />
      </TableCell>
      <TableCell className={cellClass}>{status(main, day, text)}</TableCell>
    </TableRow>
  );
}

// One lead as a block (phones): the summary, then the other three columns as label + value lines, the
// labels being the table's column names.
function LeadCard({ lead, day, lang, text, showWhyHidden }: RowProps) {
  const main = lead.events[0];
  return (
    <li className="grid gap-3 border-b py-4">
      <div>
        <LeadSummary lead={lead} lang={lang} text={text} showWhyHidden={showWhyHidden} />
      </div>
      {/* "auto" = the labels' column is as wide as the longest label. */}
      <dl className="grid grid-cols-[auto_1fr] gap-x-4 gap-y-1 text-sm">
        <dt className="text-muted-foreground">{text.columns.what}</dt>
        <dd>{text.types[main.type]}</dd>
        <dt className="text-muted-foreground">{text.columns.status}</dt>
        <dd>{status(main, day, text)}</dd>
        <dt className="text-muted-foreground">{text.columns.where}</dt>
        <dd>
          <Place event={main} text={text} />
        </dd>
      </dl>
    </li>
  );
}

type SummaryProps = { lead: Lead; lang: Locale; text: LeadTexts; showWhyHidden: boolean };

// The "Firma / prosjekt" part of a lead, shared by the table row and the phone block. A project (open tender)
// is named by its title; a contractor by its name, with its main event's title under it.
function LeadSummary({ lead, lang, text, showWhyHidden }: SummaryProps) {
  const main = lead.events[0];
  // A row named by a notice's title, not by a company: an open tender, or a contract won by several companies.
  const isProject = lead.category === "openTender" || lead.winners.length > 0;
  const winnerNames =
    lead.winners.slice(0, 5).join(", ") +
    (lead.winners.length > 5 ? ` ${fill(text.moreWinners, { count: lead.winners.length - 5 })}` : "");
  const others = lead.events.slice(1);
  const newInArea = lead.events.find((e) => e.newInArea)?.newInArea;

  // The small grey line: buyer, value, org number.
  const details = [
    main.buyerName && (main.type === "openTender" || main.type === "contractWon") ? fill(text.buyer, { name: main.buyerName }) : null,
    main.valueNok
      ? main.winnersOnNotice > 1
        ? fill(text.valueShared, { value: formatNok(main.valueNok, lang), count: main.winnersOnNotice })
        : formatNok(main.valueNok, lang)
      : null,
    lead.orgNumber ? fill(text.orgNumber, { number: lead.orgNumber }) : null,
  ].filter(Boolean);

  return (
    <>
      {/* "items-baseline": tags sit on the same line as the name's text, also when the name wraps. */}
      <div className="flex flex-wrap items-baseline gap-x-2 gap-y-1">
        {!isProject && <RiskDot level={lead.risk.level} reason={lead.risk.reason} text={text} />}
        <span className="font-medium">{isProject ? lead.name : formatName(lead.name)}</span>
        {main.work?.isFrameworkAgreement && <Tag>{text.work.framework}</Tag>}
        {main.work?.isEquipmentHire && <Tag>{text.work.equipmentHire}</Tag>}
        {!showWhyHidden && main.unsure && <Tag>{text.work.unsure}</Tag>}
      </div>
      {showWhyHidden && main.work && <div className="text-xs text-muted-foreground">{whyHidden(main.work, text)}</div>}
      {/* Usikker (Q5): the AI couldn't tell from the text, or the guide leaves this kind of work open. */}
      {!showWhyHidden && main.unsure && main.work && (
        <div className="text-xs text-muted-foreground">{whyUnsure(main.work, text)}</div>
      )}
      {/* Neither the rules nor the AI check could tell the kind of work (or the check hasn't run): shown, and said so. */}
      {!showWhyHidden && !main.unsure && main.work?.kind === "unclear" && !main.work.decidedByAi && (
        <div className="text-xs text-muted-foreground">{text.work.unclear}</div>
      )}
      {!isProject && main.title && <div className="text-sm">{main.title}</div>}
      {lead.winners.length > 0 && (
        <div className="text-sm">{fill(text.winners, { count: lead.winners.length, list: winnerNames })}</div>
      )}
      {details.length > 0 && <div className="text-xs text-muted-foreground">{details.join(" · ")}</div>}
      <Sources event={main} />
      {newInArea && (
        <div className="mt-1 flex flex-wrap items-baseline gap-2 text-xs text-muted-foreground">
          <Tag>{text.newInArea}</Tag>
          {newInArea}
        </div>
      )}
      {others.length > 0 && (
        <div className="mt-1 text-xs text-muted-foreground">
          {fill(text.moreEvents, { count: others.length, list: others.map((e) => text.types[e.type]).join(", ") })}
        </div>
      )}
      {!isProject && lead.risk.reason && <div className="text-xs text-muted-foreground">{lead.risk.reason}</div>}
    </>
  );
}

// The "Hvor" column: the municipality and km from the nearest depot, or the county; and where it comes from.
function Place({ event, text }: { event: LeadEvent; text: LeadTexts }) {
  // A national buyer's notice that only names its head office's county: the place isn't known.
  if (event.placeBasis === "buyersHeadOffice") {
    return (
      <>
        <div>{text.place.unknown}</div>
        <div className="text-xs text-muted-foreground">{fill(text.place.basisBuyersHeadOffice, { county: event.county ?? "" })}</div>
      </>
    );
  }
  if (event.place && event.distanceKm !== null) {
    const basis = { source: text.place.basisSource, buyer: text.place.basisBuyer, company: text.place.basisCompany, county: text.place.basisCounty, none: "" }[
      event.placeBasis
    ];
    return (
      <>
        <div>{fill(text.place.km, { place: event.place, km: Math.round(event.distanceKm) })}</div>
        <div className="text-xs text-muted-foreground">{basis}</div>
      </>
    );
  }
  return (
    <>
      <div>{event.county ?? text.place.unknown}</div>
      {event.county && <div className="text-xs text-muted-foreground">{text.place.unknownDistance}</div>}
    </>
  );
}

// Why a tender or contract was hidden: "Skjult: bredbånd og tele (ut fra tittelen: «bredbånd»)", or the AI's
// verdict: "Skjult: AI vurderte at arbeidet ikke bruker det du leier ut (ut fra teksten: «…»)".
function whyHidden(work: Work, text: LeadTexts): string {
  const t = text.work;
  if (work.decidedByAi) {
    return work.aiQuote ? fill(t.hiddenByAi, { value: work.aiQuote }) : t.hiddenByAiNoQuote;
  }
  const value = { value: work.basisValue ?? "" };
  const basis =
    work.basis === "title" ? fill(t.basisTitle, value)
    : work.basis === "cpv" ? fill(t.basisCpv, value)
    : work.basis === "description" ? fill(t.basisDescription, value)
    : work.basis === "ai" ? fill(t.basisAi, value)
    : "";
  return fill(t.hiddenBecause, { kind: t.kinds[work.kind], basis }).trim();
}

// Why a shown row is usikker: the AI couldn't tell ("ut fra teksten: «…»"), or the guide leaves the kind of
// work open for what the customer rents (e.g. road operation contracts).
function whyUnsure(work: Work, text: LeadTexts): string {
  const t = text.work;
  if (work.decidedByAi) {
    return work.aiQuote ? fill(t.unsureByAi, { value: work.aiQuote }) : t.unsureByAiNoQuote;
  }
  return fill(t.unsureByRule, { kind: t.kinds[work.kind] });
}

// The "Status" column: a fact with a date.
function status(e: LeadEvent, day: (iso: string) => string, text: LeadTexts): string {
  switch (e.type) {
    case "openTender":
      return e.deadline ? fill(text.status.deadline, { date: day(e.deadline) }) : text.status.noDeadline;
    case "contractWon":
      return fill(text.status.awarded, { date: day(e.publishedOn) });
    case "jobAd":
      return e.deadline ? fill(text.status.applyBy, { date: day(e.deadline) }) : fill(text.status.published, { date: day(e.publishedOn) });
    case "newLeader":
      return fill(text.status.leaderFrom, { date: day(e.publishedOn) });
    case "newCompany":
      return fill(text.status.registered, { date: day(e.publishedOn) });
    default:
      return day(e.publishedOn);
  }
}

// Links to every source of the main event ("Doffin ↗ · TED ↗"), so each fact can be checked.
function Sources({ event }: { event: LeadEvent }) {
  return (
    <div className="text-xs">
      {event.sources.map((s, i) => (
        <span key={s.url}>
          {i > 0 && " · "}
          <a href={s.url} target="_blank" rel="noreferrer" className="underline underline-offset-2 hover:text-foreground">
            {s.source} ↗
          </a>
        </span>
      ))}
    </div>
  );
}

// The risk flag as a coloured dot; it never changes the order. The words are for screen readers and hovering.
// "mb-px" lifts it a little off the text line it sits on (the row lines things up by their text baseline).
function RiskDot({ level, reason, text }: { level: RiskLevel; reason: string | null; text: LeadTexts }) {
  const colour = { green: "bg-green-600", yellow: "bg-yellow-500", red: "bg-red-600", unknown: "bg-muted-foreground/30" }[level];
  const label = `${text.risk.label}: ${text.risk[level]}${reason ? ` – ${reason}` : ""}`;
  return <span className={cn("mb-px inline-block size-2.5 shrink-0 rounded-full", colour)} title={label} aria-label={label} role="img" />;
}

// A small label next to a name ("Rammeavtale", "Usikker", "Ny i området"): a light grey background, no border.
function Tag({ children }: { children: ReactNode }) {
  return <span className="rounded-sm bg-muted px-1.5 py-0.5 text-xs whitespace-nowrap text-muted-foreground">{children}</span>;
}
