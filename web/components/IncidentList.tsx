import Link from "next/link";
import type { Incident } from "@/lib/types";
import { formatDate, formatDuration, timeAgo } from "@/lib/format";

export function IncidentList({ incidents, showSite = true, empty = "Sin incidentes en este período." }: { incidents: Incident[]; showSite?: boolean; empty?: string }) {
  if (incidents.length === 0) return <p className="px-5 py-8 text-center text-sm text-fg-muted">{empty}</p>;
  return (
    <ol className="divide-y divide-line">
      {incidents.map((i) => {
        const open = i.endedAt === null;
        return (
          <li key={i.id} className="flex gap-3 px-5 py-3">
            <span className={`mt-1.5 h-1.5 w-1.5 shrink-0 rounded-full ${open ? "bg-down" : "bg-fg-faint"}`} />
            <div className="min-w-0 flex-1">
              <div className="flex items-baseline justify-between gap-3">
                <p className="truncate text-sm">
                  {showSite ? (
                    <Link href={`/sites/${i.siteId}`} className="font-medium hover:text-brand">{i.siteName}</Link>
                  ) : (
                    <span className="font-medium">{open ? "Caída en curso" : "Caída resuelta"}</span>
                  )}
                </p>
                <span className={`num shrink-0 text-xs ${open ? "text-down" : "text-fg-muted"}`}>
                  {open ? "en curso" : formatDuration(i.durationSeconds)}
                </span>
              </div>
              <p className="truncate text-xs text-fg-muted">{i.cause}</p>
              <p className="mt-0.5 text-[11px] text-fg-faint" title={formatDate(i.startedAt)}>{timeAgo(i.startedAt)}</p>
            </div>
          </li>
        );
      })}
    </ol>
  );
}
