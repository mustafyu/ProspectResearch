"use client";

import type { FormEvent, ReactNode } from "react";
import { buttonVariants } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { Switch } from "@/components/ui/switch";
import type { LeadTexts } from "@/i18n/dictionaries";
import { fill } from "@/i18n/fill";
import { rentalCodes, type LeadSearchRequest, type RentalCode } from "@/lib/api";
import { cn } from "@/lib/utils";

// The same limit as the API (LeadEndpoints.MaxDepots).
const MAX_DEPOTS = 5;

// The delivery distances to choose from, in km; null = the whole county of each depot.
const RADIUS_CHOICES: (number | null)[] = [15, 30, 50, null];

type Props = {
  setup: LeadSearchRequest;
  onChange: (setup: LeadSearchRequest) => void;
  onSubmit: () => void;
  isSearching: boolean;
  text: LeadTexts;
};

/**
 * The rental firm's setup for the search (PRODUCT_DIRECTION.md "Customer setup"): what they rent, their depot
 * address(es), how far they deliver, and whether to show the big contractors. The parent (LeadSearch) keeps
 * the values, so this form only shows them and reports changes ("controlled" inputs).
 * Laid out like a printed form: each question is a row under a thin line, with its label on the left.
 */
export function LeadSetupForm({ setup, onChange, onSubmit, isSearching, text }: Props) {
  function toggleRental(code: RentalCode) {
    const rents = setup.rents.includes(code) ? setup.rents.filter((c) => c !== code) : [...setup.rents, code];
    onChange({ ...setup, rents });
  }

  function setDepot(index: number, address: string) {
    onChange({ ...setup, depots: setup.depots.map((d, i) => (i === index ? address : d)) });
  }

  function handleSubmit(event: FormEvent) {
    event.preventDefault(); // stop the browser from reloading the page
    onSubmit();
  }

  return (
    <form onSubmit={handleSubmit} className="border-b">
      <Row label={text.rentsLabel}>
        {/* Each rental type is a real checkbox (hidden, but still focusable and read by screen readers) inside
            a label drawn as a tag: "has-checked:" styles the tag when its checkbox is ticked. */}
        <div role="group" aria-label={text.rentsLabel} className="flex flex-wrap gap-2">
          {rentalCodes.map((code) => (
            <label
              key={code}
              className="cursor-pointer rounded-md border px-3 py-1.5 text-sm select-none hover:border-foreground/40 has-checked:border-primary has-checked:bg-primary has-checked:text-primary-foreground has-focus-visible:ring-3 has-focus-visible:ring-ring/50"
            >
              <input
                type="checkbox"
                className="sr-only"
                checked={setup.rents.includes(code)}
                onChange={() => toggleRental(code)}
              />
              {text.rentals[code]}
            </label>
          ))}
        </div>
      </Row>

      <Row label={<Label htmlFor="depot-0">{text.depotsLabel}</Label>}>
        <div className="grid gap-2">
          {setup.depots.map((depot, index) => (
            <div key={index} className="flex max-w-md items-center gap-4">
              <Input
                id={`depot-${index}`}
                value={depot}
                placeholder={text.depotPlaceholder}
                onChange={(e) => setDepot(index, e.target.value)}
              />
              {/* A plain text link, like "+ Legg til depot" below (no icon). */}
              {setup.depots.length > 1 && (
                <button
                  type="button"
                  className="shrink-0 text-sm text-muted-foreground underline-offset-4 hover:text-foreground hover:underline"
                  onClick={() => onChange({ ...setup, depots: setup.depots.filter((_, i) => i !== index) })}
                >
                  {text.removeDepot}
                </button>
              )}
            </div>
          ))}
          {setup.depots.length < MAX_DEPOTS && (
            <button
              type="button"
              className="w-fit text-sm text-muted-foreground underline-offset-4 hover:text-foreground hover:underline"
              onClick={() => onChange({ ...setup, depots: [...setup.depots, ""] })}
            >
              + {text.addDepot}
            </button>
          )}
        </div>
      </Row>

      <Row label={text.radiusLabel}>
        {/* One choice of four, drawn as a joined row of buttons; aria-pressed tells screen readers which is on. */}
        <div role="group" aria-label={text.radiusLabel} className="inline-flex w-fit divide-x overflow-hidden rounded-md border">
          {RADIUS_CHOICES.map((radius) => (
            <button
              key={radius ?? "county"}
              type="button"
              aria-pressed={setup.radiusKm === radius}
              className={cn(
                "px-3 py-1.5 text-sm tabular-nums",
                setup.radiusKm === radius ? "bg-primary text-primary-foreground" : "hover:bg-muted",
              )}
              onClick={() => onChange({ ...setup, radiusKm: radius })}
            >
              {radius === null ? text.radiusCounty : fill(text.radiusKm, { km: radius })}
            </button>
          ))}
        </div>
      </Row>

      <Row label={text.moreChoices}>
        <div className="grid gap-4">
          <SwitchRow
            id="include-big"
            checked={setup.includeBigContractors}
            onChange={(on) => onChange({ ...setup, includeBigContractors: on })}
            label={text.includeBig}
            help={text.includeBigHelp}
          />
          <SwitchRow
            id="include-openers"
            checked={setup.includeOpeners}
            onChange={(on) => onChange({ ...setup, includeOpeners: on })}
            label={text.includeOpeners}
            help={text.includeOpenersHelp}
          />
        </div>
      </Row>

      <Row label="">
        {/* The page's main action, in the accent colour (globals.css "brand"). */}
        <button
          type="submit"
          disabled={isSearching}
          className={cn(buttonVariants({ size: "lg" }), "h-10 w-fit px-5 bg-brand text-brand-foreground hover:bg-brand/90")}
        >
          {isSearching ? text.submitting : text.submit}
        </button>
      </Row>
    </form>
  );
}

// One question of the form: a thin line above, the label on the left (above on small screens), the answer on the right.
function Row({ label, children }: { label: ReactNode; children: ReactNode }) {
  return (
    <div className="grid gap-3 border-t py-5 md:grid-cols-[14rem_1fr] md:gap-8">
      <div className="text-sm font-medium">{label}</div>
      {children}
    </div>
  );
}

// A switch with its label and a line of help under it.
function SwitchRow(props: { id: string; checked: boolean; onChange: (on: boolean) => void; label: string; help: string }) {
  return (
    <div className="flex items-start gap-3">
      <Switch id={props.id} checked={props.checked} onCheckedChange={props.onChange} />
      <div className="grid gap-1">
        <Label htmlFor={props.id}>{props.label}</Label>
        <p className="text-xs text-muted-foreground">{props.help}</p>
      </div>
    </div>
  );
}
