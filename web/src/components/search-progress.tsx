import { Progress } from "@/components/ui/progress";
import type { SearchTexts } from "@/i18n/dictionaries";
import type { SearchStatusResponse } from "@/lib/api";

type Props = { status: SearchStatusResponse | null; text: SearchTexts["progress"] };

/** Shows what the running search is doing, e.g. "Looking up contact info 12/30", with a progress bar. */
export function SearchProgress({ status, text }: Props) {
  const progress = status?.progress;
  // The stage text itself comes from the C# API (English for now; milestone L1 translates it).
  const stage = status?.status === "queued" ? text.queued : progress?.stage ?? text.starting;

  // A percentage when the stage has a count; null makes the bar "indeterminate" (it just shows activity).
  const hasCount = progress !== undefined && progress.total > 0;
  const percent = hasCount ? Math.round((progress.done / progress.total) * 100) : null;

  return (
    <div className="grid gap-3 rounded-xl border p-5">
      <div className="flex items-baseline justify-between gap-4 text-sm">
        <span className="font-medium">{stage}…</span>
        {hasCount && (
          <span className="tabular-nums text-muted-foreground">
            {progress.done}/{progress.total}
          </span>
        )}
      </div>
      <Progress value={percent} />
      <p className="text-xs text-muted-foreground">{text.note}</p>
    </div>
  );
}
