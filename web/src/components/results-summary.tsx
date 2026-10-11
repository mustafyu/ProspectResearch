import { DownloadIcon, SparklesIcon, TriangleAlertIcon } from "lucide-react";
import { Alert, AlertDescription, AlertTitle } from "@/components/ui/alert";
import { buttonVariants } from "@/components/ui/button";
import { csvDownloadUrl, excelDownloadUrl, type SearchResult } from "@/lib/api";

type Props = { result: SearchResult; searchId: string };

/** Above the table: how complete the data is, what the AI cost, any warnings, and the download buttons. */
export function ResultsSummary({ result, searchId }: Props) {
  const { coverage, ai, warnings } = result;

  const stats = [
    { label: "Companies", value: coverage.total },
    { label: "Contact person", value: `${coverage.withContactPerson}/${coverage.total}` },
    { label: "Website", value: `${coverage.withWebsite}/${coverage.total}` },
    { label: "Email", value: `${coverage.withEmail}/${coverage.total}` },
    { label: "Revenue", value: `${coverage.withRevenue}/${coverage.total}` },
  ];

  return (
    <div className="grid gap-4">
      <div className="flex flex-wrap items-end justify-between gap-4">
        <dl className="flex flex-wrap gap-x-8 gap-y-2">
          {stats.map((stat) => (
            <div key={stat.label}>
              <dt className="text-xs text-muted-foreground">{stat.label}</dt>
              <dd className="text-lg font-semibold tabular-nums">{stat.value}</dd>
            </div>
          ))}
        </dl>

        {/* Plain links: the API sends the file and the browser downloads it. */}
        <div className="flex gap-2">
          <a href={excelDownloadUrl(searchId)} className={buttonVariants({ variant: "outline" })}>
            <DownloadIcon /> Excel
          </a>
          <a href={csvDownloadUrl(searchId)} className={buttonVariants({ variant: "outline" })}>
            <DownloadIcon /> CSV
          </a>
        </div>
      </div>

      {ai && (
        <p className="flex items-center gap-2 text-xs text-muted-foreground">
          <SparklesIcon className="size-3.5" />
          Ranked by AI ({ai.model}): {ai.inputTokens.toLocaleString("en")} input +{" "}
          {ai.outputTokens.toLocaleString("en")} output tokens, about ${ai.estimatedCostUsd.toFixed(4)}.
        </p>
      )}

      {warnings.length > 0 && (
        <Alert>
          <TriangleAlertIcon />
          <AlertTitle>Some things didn&apos;t work</AlertTitle>
          <AlertDescription>
            <ul className="list-disc pl-4">
              {warnings.map((warning) => (
                <li key={warning}>{warning}</li>
              ))}
            </ul>
          </AlertDescription>
        </Alert>
      )}
    </div>
  );
}
