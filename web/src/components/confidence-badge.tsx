import { Badge } from "@/components/ui/badge";
import type { SearchTexts } from "@/i18n/dictionaries";
import type { Prospect } from "@/lib/api";

type Props = { prospect: Prospect; text: SearchTexts["confidence"] };

/** The AI's verdict as a small label: "High", "Medium", "Low", or "Weak fit". Nothing if the AI didn't run. */
export function ConfidenceBadge({ prospect, text }: Props) {
  if (prospect.goodFit === false) {
    return <Badge variant="destructive">{text.weakFit}</Badge>;
  }
  if (prospect.confidence === "") {
    return null;
  }

  const variant = prospect.confidence === "high" ? "default" : prospect.confidence === "medium" ? "secondary" : "outline";
  // text[prospect.confidence] picks text.high, text.medium or text.low.
  return <Badge variant={variant}>{text[prospect.confidence]}</Badge>;
}
