"use client";

import type { FormEvent } from "react";
import { PlusIcon, SearchIcon, XIcon } from "lucide-react";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { Switch } from "@/components/ui/switch";
import type { LeadTexts } from "@/i18n/dictionaries";
import { fill } from "@/i18n/fill";
import { rentalCodes, type LeadSearchRequest, type RentalCode } from "@/lib/api";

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
    <form onSubmit={handleSubmit} className="grid gap-6 rounded-lg border p-6">
      <fieldset className="grid gap-3">
        <legend className="mb-2 text-sm font-medium">{text.rentsLabel}</legend>
        <div className="grid gap-2 sm:grid-cols-2 lg:grid-cols-3">
          {rentalCodes.map((code) => (
            <label key={code} className="flex items-center gap-2 text-sm">
              <input
                type="checkbox"
                className="size-4 accent-primary"
                checked={setup.rents.includes(code)}
                onChange={() => toggleRental(code)}
              />
              {text.rentals[code]}
            </label>
          ))}
        </div>
      </fieldset>

      <div className="grid gap-2">
        <Label htmlFor="depot-0">{text.depotsLabel}</Label>
        {setup.depots.map((depot, index) => (
          <div key={index} className="flex gap-2">
            <Input
              id={`depot-${index}`}
              value={depot}
              placeholder={text.depotPlaceholder}
              onChange={(e) => setDepot(index, e.target.value)}
              className="max-w-md"
            />
            {setup.depots.length > 1 && (
              <Button
                type="button"
                variant="ghost"
                size="icon"
                aria-label={text.removeDepot}
                onClick={() => onChange({ ...setup, depots: setup.depots.filter((_, i) => i !== index) })}
              >
                <XIcon />
              </Button>
            )}
          </div>
        ))}
        {setup.depots.length < MAX_DEPOTS && (
          <Button
            type="button"
            variant="outline"
            size="sm"
            className="w-fit"
            onClick={() => onChange({ ...setup, depots: [...setup.depots, ""] })}
          >
            <PlusIcon />
            {text.addDepot}
          </Button>
        )}
      </div>

      <fieldset className="grid gap-2">
        <legend className="mb-2 text-sm font-medium">{text.radiusLabel}</legend>
        <div className="flex flex-wrap gap-2">
          {RADIUS_CHOICES.map((radius) => (
            <Button
              key={radius ?? "county"}
              type="button"
              size="sm"
              variant={setup.radiusKm === radius ? "default" : "outline"}
              onClick={() => onChange({ ...setup, radiusKm: radius })}
            >
              {radius === null ? text.radiusCounty : fill(text.radiusKm, { km: radius })}
            </Button>
          ))}
        </div>
      </fieldset>

      <div className="flex items-start gap-3">
        <Switch
          id="include-big"
          checked={setup.includeBigContractors}
          onCheckedChange={(on) => onChange({ ...setup, includeBigContractors: on })}
        />
        <div className="grid gap-1">
          <Label htmlFor="include-big">{text.includeBig}</Label>
          <p className="text-xs text-muted-foreground">{text.includeBigHelp}</p>
        </div>
      </div>

      <div className="flex items-start gap-3">
        <Switch
          id="include-openers"
          checked={setup.includeOpeners}
          onCheckedChange={(on) => onChange({ ...setup, includeOpeners: on })}
        />
        <div className="grid gap-1">
          <Label htmlFor="include-openers">{text.includeOpeners}</Label>
          <p className="text-xs text-muted-foreground">{text.includeOpenersHelp}</p>
        </div>
      </div>

      <Button type="submit" disabled={isSearching} className="w-fit">
        <SearchIcon />
        {isSearching ? text.submitting : text.submit}
      </Button>
    </form>
  );
}
