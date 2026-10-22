"use client";

import { useEffect, useState, type FormEvent } from "react";
import { SearchIcon } from "lucide-react";
import { MunicipalityPicker } from "@/components/municipality-picker";
import { Alert, AlertDescription } from "@/components/ui/alert";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { Textarea } from "@/components/ui/textarea";
import type { SearchTexts } from "@/i18n/dictionaries";
import { fill } from "@/i18n/fill";
import { errorMessage, getMunicipalities, type Municipality, type StartSearchRequest } from "@/lib/api";

// Same limits as the API (ProspectSearchService.MaxResultsLimit and MaxProductDescriptionLength),
// so the form can't send what the API rejects.
const MAX_RESULTS_LIMIT = 100;
const MAX_PRODUCT_LENGTH = 500;
const OSLO = "0301";

// What the form collects: everything in a search request except the language, which the page adds.
// Omit<Type, "key"> means "Type without that key".
export type SearchFormValues = Omit<StartSearchRequest, "language">;

type Props = {
  onSearch: (values: SearchFormValues) => void;
  isRunning: boolean;
  text: SearchTexts["form"];
};

/**
 * The search form: where, how big (employees, from–to), how many, and what the user sells.
 * The kind of company isn't a choice: we always search contractors (the API's default, 41 + 42).
 */
export function SearchForm({ onSearch, isRunning, text }: Props) {
  const [municipalities, setMunicipalities] = useState<Municipality[]>([]);
  const [loadError, setLoadError] = useState<string | null>(null);
  const [formError, setFormError] = useState<string | null>(null);

  const [municipality, setMunicipality] = useState<Municipality | null>(null);
  const [minEmployees, setMinEmployees] = useState(10);
  const [maxEmployees, setMaxEmployees] = useState<number | null>(null); // null = no upper limit
  const [maxResults, setMaxResults] = useState(20);
  const [productDescription, setProductDescription] = useState("");

  // Load the municipality list once, when the form first appears. Oslo is picked to start with.
  useEffect(() => {
    getMunicipalities()
      .then((list) => {
        setMunicipalities(list);
        setMunicipality(list.find((m) => m.number === OSLO) ?? null);
      })
      .catch((e: unknown) => setLoadError(errorMessage(e)));
  }, []);

  function handleSubmit(event: FormEvent) {
    event.preventDefault(); // stop the browser from reloading the page
    if (!municipality) return;

    // The API checks this too; checking here gives a clear message straight away.
    if (maxEmployees !== null && maxEmployees < minEmployees) {
      setFormError(text.employeesInvalid);
      return;
    }
    setFormError(null);

    onSearch({
      municipalityNumber: municipality.number,
      minEmployees,
      maxEmployees,
      maxResults,
      productDescription: productDescription.trim(),
    });
  }

  return (
    <form onSubmit={handleSubmit} className="grid gap-5">
      {loadError && (
        <Alert variant="destructive">
          <AlertDescription>{fill(text.loadError, { error: loadError })}</AlertDescription>
        </Alert>
      )}

      <div className="grid gap-4 sm:grid-cols-[2fr_1fr_1fr_1fr]">
        <div className="grid gap-2">
          <Label>{text.municipality}</Label>
          <MunicipalityPicker
            municipalities={municipalities}
            value={municipality}
            onChange={setMunicipality}
            disabled={isRunning || municipalities.length === 0}
            text={text}
          />
        </div>
        <div className="grid gap-2">
          <Label htmlFor="min-employees">{text.minEmployees}</Label>
          <Input
            id="min-employees"
            type="number"
            min={0}
            value={minEmployees}
            onChange={(e) => setMinEmployees(Number(e.target.value))}
            disabled={isRunning}
          />
        </div>
        <div className="grid gap-2">
          <Label htmlFor="max-employees">{text.maxEmployees}</Label>
          {/* An empty field means "no limit", so it's kept as null instead of 0. */}
          <Input
            id="max-employees"
            type="number"
            min={0}
            placeholder={text.noMax}
            value={maxEmployees ?? ""}
            onChange={(e) => setMaxEmployees(e.target.value === "" ? null : Number(e.target.value))}
            disabled={isRunning}
          />
        </div>
        <div className="grid gap-2">
          <Label htmlFor="max-results">{text.maxResults}</Label>
          <Input
            id="max-results"
            type="number"
            min={1}
            max={MAX_RESULTS_LIMIT}
            value={maxResults}
            onChange={(e) => setMaxResults(Number(e.target.value))}
            disabled={isRunning}
          />
        </div>
      </div>

      <div className="grid gap-2">
        <Label htmlFor="product">{text.product}</Label>
        {/* maxLength: the browser stops typing (and pasting) at the limit. */}
        <Textarea
          id="product"
          placeholder={text.productPlaceholder}
          value={productDescription}
          onChange={(e) => setProductDescription(e.target.value)}
          disabled={isRunning}
          maxLength={MAX_PRODUCT_LENGTH}
          rows={2}
        />
        <div className="flex justify-between gap-4 text-xs text-muted-foreground">
          <p>{text.productHelp}</p>
          <p className="shrink-0 tabular-nums">
            {fill(text.productCount, { count: productDescription.length, max: MAX_PRODUCT_LENGTH })}
          </p>
        </div>
      </div>

      {formError && (
        <Alert variant="destructive">
          <AlertDescription>{formError}</AlertDescription>
        </Alert>
      )}

      <div>
        <Button type="submit" size="lg" disabled={isRunning || !municipality}>
          <SearchIcon />
          {isRunning ? text.submitting : text.submit}
        </Button>
      </div>
    </form>
  );
}
