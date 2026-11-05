import type { LeadTexts } from "@/i18n/dictionaries";
import { intlLocales, type Locale } from "@/i18n/locales";
import type { CollectorRun } from "@/lib/api";

type Props = { runs: CollectorRun[]; lang: Locale; text: LeadTexts["collection"] };

/**
 * One small line above the lead list saying how fresh the data is, per collection step:
 * "Data hentet: Doffin 5. nov. 18:28 · TED 5. nov. 18:24 · NAV henter nå · Nye firma ikke hentet ennå".
 * During the first, long collection run this explains a thin or empty list. The steps come from the API in
 * the order they run (see Core's CollectorStep).
 */
export function CollectionStatus({ runs, lang, text }: Props) {
  if (runs.length === 0) {
    return <p className="text-xs text-muted-foreground">{text.unknown}</p>;
  }

  // "5. nov. 18:28" / "5 Nov, 18:28", in the user's own time zone (the API sends UTC).
  const time = new Intl.DateTimeFormat(intlLocales[lang], { day: "numeric", month: "short", hour: "2-digit", minute: "2-digit" });
  // An unknown step code (a newer API than this page) is shown as it is.
  const stepName = (step: string) => (text.steps as Record<string, string>)[step] ?? step;

  const parts = runs.map((run) => {
    const name = stepName(run.step);
    if (run.isRunning) return `${name} ${text.running}`;
    if (run.succeededAt === null) return `${name} ${text.never}`;
    const when = time.format(new Date(run.succeededAt));
    return run.lastRunFailed ? `${name} ${when} (${text.failed})` : `${name} ${when}`;
  });

  return (
    <p className="text-xs text-muted-foreground">
      {text.label} {parts.join(" · ")}
    </p>
  );
}
