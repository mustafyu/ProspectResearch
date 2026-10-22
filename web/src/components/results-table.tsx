"use client";

import { useMemo, useState } from "react";
import { ArrowDownIcon, ArrowUpIcon, MailIcon, XIcon } from "lucide-react";
import { ConfidenceBadge } from "@/components/confidence-badge";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { Switch } from "@/components/ui/switch";
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from "@/components/ui/table";
import type { SearchTexts } from "@/i18n/dictionaries";
import { fill } from "@/i18n/fill";
import type { Locale } from "@/i18n/locales";
import type { Prospect } from "@/lib/api";
import { filterProspects, hasActiveFilters, noFilters, type ProspectFilters } from "@/lib/prospect-filters";
import { formatName, formatNok, formatPercent } from "@/lib/format";

type SortKey = "rank" | "name" | "score" | "revenue" | "growth" | "employees";
type Sort = { key: SortKey; ascending: boolean };

// How to read the value to sort by from a prospect. null = unknown, always sorted last.
const sortValue: Record<SortKey, (p: Prospect) => number | string | null> = {
  rank: (p) => p.rank,
  name: (p) => p.name,
  score: (p) => p.score,
  revenue: (p) => p.accounts?.revenue ?? null,
  growth: (p) => p.accounts?.growthPercent ?? null,
  employees: (p) => p.employeeCount,
};

type Props = {
  prospects: Prospect[];
  onSelect: (prospect: Prospect) => void;
  lang: Locale;
  text: SearchTexts["table"];
  confidenceText: SearchTexts["confidence"];
};

type SortableHeadProps = {
  label: string;
  sortKey: SortKey;
  sort: Sort;
  onSort: (key: SortKey) => void;
  className?: string;
};

/** A column header you can click to sort by that column. Shows an arrow on the active one. */
function SortableHead({ label, sortKey, sort, onSort, className }: SortableHeadProps) {
  const active = sort.key === sortKey;
  const Arrow = sort.ascending ? ArrowUpIcon : ArrowDownIcon;
  return (
    <TableHead className={className}>
      <button type="button" onClick={() => onSort(sortKey)} className="inline-flex items-center gap-1 hover:text-foreground">
        {label}
        {active && <Arrow className="size-3.5" />}
      </button>
    </TableHead>
  );
}

/**
 * The results as a table you can filter, sort (click a column header) and click through to details.
 * The filter rules themselves are in lib/prospect-filters.ts.
 */
export function ResultsTable({ prospects, onSelect, lang, text, confidenceText }: Props) {
  const [filters, setFilters] = useState<ProspectFilters>(noFilters);
  const [sort, setSort] = useState<Sort>({ key: "rank", ascending: true });

  // The AI filter only makes sense if the AI ranking ran.
  const hasAi = prospects.some((p) => p.goodFit !== null);

  // Changes one filter and keeps the others. "keyof ProspectFilters" = the name of one of its fields.
  function setFilter<K extends keyof ProspectFilters>(key: K, value: ProspectFilters[K]) {
    setFilters((current) => ({ ...current, [key]: value }));
  }

  // The on/off switches, in the order they're shown.
  const switches: { key: "goodFitOnly" | "withEmailOnly" | "withWebsiteOnly" | "withContactOnly" | "growingOnly"; label: string }[] = [
    ...(hasAi ? [{ key: "goodFitOnly" as const, label: text.hideWeakFits }] : []),
    { key: "withContactOnly", label: text.onlyWithContact },
    { key: "withEmailOnly", label: text.onlyWithEmail },
    { key: "withWebsiteOnly", label: text.onlyWithWebsite },
    { key: "growingOnly", label: text.onlyGrowing },
  ];

  // useMemo: only recalculate when the inputs change, not on every render.
  const visible = useMemo(() => {
    const filtered = filterProspects(prospects, filters);

    // Sort a copy ([...filtered]) so the original list isn't changed.
    const read = sortValue[sort.key];
    return [...filtered].sort((a, b) => {
      const x = read(a);
      const y = read(b);
      if (x === null && y === null) return 0;
      if (x === null) return 1; // unknown values always last
      if (y === null) return -1;
      const order = typeof x === "string" ? x.localeCompare(String(y), "nb") : x - (y as number);
      return sort.ascending ? order : -order;
    });
  }, [prospects, filters, sort]);

  // Clicking the same column again flips the direction. Numbers start high-to-low, names A-to-Z.
  function sortBy(key: SortKey) {
    setSort((current) =>
      current.key === key
        ? { key, ascending: !current.ascending }
        : { key, ascending: key === "rank" || key === "name" },
    );
  }

  // The props every sortable column header needs.
  const sortProps = { sort, onSort: sortBy };

  return (
    <div className="grid gap-3">
      {/* Line 1: the free-text filter. */}
      <Input
        placeholder={text.filterPlaceholder}
        value={filters.text}
        onChange={(e) => setFilter("text", e.target.value)}
        className="max-w-md"
      />

      {/* Line 2: the on/off switches, how many are shown, and "Reset filters" when any filter is on. */}
      <div className="flex flex-wrap items-center gap-x-6 gap-y-3">
        {switches.map((item) => (
          <div key={item.key} className="flex items-center gap-2">
            <Switch id={item.key} checked={filters[item.key]} onCheckedChange={(on) => setFilter(item.key, on)} />
            <Label htmlFor={item.key}>{item.label}</Label>
          </div>
        ))}
        <span className="text-sm text-muted-foreground">
          {fill(text.showing, { visible: visible.length, total: prospects.length })}
        </span>
        {hasActiveFilters(filters) && (
          <Button type="button" size="sm" variant="ghost" onClick={() => setFilters(noFilters)}>
            <XIcon /> {text.resetFilters}
          </Button>
        )}
      </div>

      <div className="rounded-xl border">
        <Table>
          <TableHeader>
            <TableRow>
              <SortableHead label={text.rank} sortKey="rank" className="w-12" {...sortProps} />
              <SortableHead label={text.company} sortKey="name" {...sortProps} />
              <SortableHead label={text.score} sortKey="score" className="text-right" {...sortProps} />
              {hasAi && <TableHead>{text.ai}</TableHead>}
              <SortableHead label={text.revenue} sortKey="revenue" className="text-right" {...sortProps} />
              <SortableHead label={text.growth} sortKey="growth" className="text-right" {...sortProps} />
              <SortableHead label={text.employees} sortKey="employees" className="text-right" {...sortProps} />
              <TableHead>{text.contact}</TableHead>
            </TableRow>
          </TableHeader>
          <TableBody>
            {visible.map((p) => (
              <TableRow key={p.orgNumber} onClick={() => onSelect(p)} className="cursor-pointer">
                <TableCell className="tabular-nums text-muted-foreground">{p.rank}</TableCell>
                <TableCell>
                  {/* A real button, so the details can also be opened with the keyboard. */}
                  <button type="button" onClick={() => onSelect(p)} className="text-left font-medium hover:underline">
                    {formatName(p.name)}
                  </button>
                  <div className="text-xs text-muted-foreground">
                    {formatName(p.municipality)} · {p.industryDescription}
                  </div>
                </TableCell>
                <TableCell className="text-right font-semibold tabular-nums">{p.score}</TableCell>
                {hasAi && (
                  <TableCell>
                    <ConfidenceBadge prospect={p} text={confidenceText} />
                  </TableCell>
                )}
                <TableCell className="text-right tabular-nums">
                  {p.accounts?.revenue != null ? formatNok(p.accounts.revenue, lang) : "–"}
                </TableCell>
                <TableCell className="text-right tabular-nums">
                  {p.accounts?.growthPercent != null ? formatPercent(p.accounts.growthPercent) : "–"}
                </TableCell>
                <TableCell className="text-right tabular-nums">{p.employeeCount}</TableCell>
                <TableCell>
                  {p.contact.name ? (
                    <>
                      <div>{p.contact.name}</div>
                      <div className="text-xs text-muted-foreground">{p.contact.role}</div>
                    </>
                  ) : (
                    <span className="text-muted-foreground">{text.notRegistered}</span>
                  )}
                  {p.contact.email && (
                    <div className="flex items-center gap-1 text-xs text-muted-foreground">
                      <MailIcon className="size-3" /> {p.contact.email}
                    </div>
                  )}
                </TableCell>
              </TableRow>
            ))}
            {visible.length === 0 && (
              <TableRow>
                <TableCell colSpan={hasAi ? 8 : 7} className="py-8 text-center text-muted-foreground">
                  {text.noMatch}
                </TableCell>
              </TableRow>
            )}
          </TableBody>
        </Table>
      </div>
    </div>
  );
}
