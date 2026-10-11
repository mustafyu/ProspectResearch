"use client";

import { useEffect, useState, type FormEvent } from "react";
import { SearchIcon } from "lucide-react";
import { MunicipalityPicker } from "@/components/municipality-picker";
import { Alert, AlertDescription } from "@/components/ui/alert";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { Textarea } from "@/components/ui/textarea";
import { errorMessage, getMunicipalities, type Municipality, type StartSearchRequest } from "@/lib/api";

// Same limits as the API (ProspectSearchService.MaxResultsLimit), so the form can't send what the API rejects.
const MAX_RESULTS_LIMIT = 100;
const OSLO = "0301";

type Props = {
  onSearch: (request: StartSearchRequest) => void;
  isRunning: boolean;
};

/** The search form: where, how big, how many, and what the user sells. */
export function SearchForm({ onSearch, isRunning }: Props) {
  const [municipalities, setMunicipalities] = useState<Municipality[]>([]);
  const [loadError, setLoadError] = useState<string | null>(null);

  const [municipality, setMunicipality] = useState<Municipality | null>(null);
  const [minEmployees, setMinEmployees] = useState(10);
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

    onSearch({
      municipalityNumber: municipality.number,
      minEmployees,
      maxResults,
      productDescription: productDescription.trim(),
    });
  }

  return (
    <form onSubmit={handleSubmit} className="grid gap-5">
      {loadError && (
        <Alert variant="destructive">
          <AlertDescription>Couldn&apos;t load municipalities: {loadError}</AlertDescription>
        </Alert>
      )}

      <div className="grid gap-4 sm:grid-cols-[2fr_1fr_1fr]">
        <div className="grid gap-2">
          <Label>Municipality</Label>
          <MunicipalityPicker
            municipalities={municipalities}
            value={municipality}
            onChange={setMunicipality}
            disabled={isRunning || municipalities.length === 0}
          />
        </div>
        <div className="grid gap-2">
          <Label htmlFor="min-employees">Minimum employees</Label>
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
          <Label htmlFor="max-results">How many companies</Label>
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
        <Label htmlFor="product">What are you selling?</Label>
        <Textarea
          id="product"
          placeholder="e.g. project-management software for construction companies with 20–200 employees"
          value={productDescription}
          onChange={(e) => setProductDescription(e.target.value)}
          disabled={isRunning}
          rows={2}
        />
        <p className="text-xs text-muted-foreground">
          Used by the AI to rank companies and write the reasons. Leave it empty to skip the AI (free).
        </p>
      </div>

      <div>
        <Button type="submit" size="lg" disabled={isRunning || !municipality}>
          <SearchIcon />
          {isRunning ? "Searching…" : "Find prospects"}
        </Button>
      </div>
    </form>
  );
}
