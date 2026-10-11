import { Badge } from "@/components/ui/badge";
import type { Prospect } from "@/lib/api";
import { capitalize } from "@/lib/format";

/** The AI's verdict as a small label: "High", "Medium", "Low", or "Weak fit". Nothing if the AI didn't run. */
export function ConfidenceBadge({ prospect }: { prospect: Prospect }) {
  if (prospect.goodFit === false) {
    return <Badge variant="destructive">Weak fit</Badge>;
  }
  if (prospect.confidence === "") {
    return null;
  }

  const variant = prospect.confidence === "high" ? "default" : prospect.confidence === "medium" ? "secondary" : "outline";
  return <Badge variant={variant}>{capitalize(prospect.confidence)}</Badge>;
}
