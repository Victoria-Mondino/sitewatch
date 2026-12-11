"use client";

import Link from "next/link";
import clsx from "clsx";
import { ShieldCheck } from "lucide-react";
import type { SiteSummary } from "@/lib/types";
import { formatMs, formatUptime, hostOf, seoTone, sslTone, timeAgo, uptimeTone } from "@/lib/format";
import { Badge, Skeleton, StatusDot, toneText } from "./ui";
import { Sparkline } from "./Sparkline";

const cols = "grid-cols-[minmax(0,1fr)_auto] md:grid-cols-[minmax(0,2.2fr)_1fr_0.8fr_112px_0.7fr_0.6fr_0.9fr]";

export function SiteTable({ sites, actions }: { sites: SiteSummary[]; actions?: (s: SiteSummary) => React.ReactNode }) {
  return (
    <div role="table" aria-label="Sitios monitoreados">
      <div role="row" className={clsx("hidden gap-4 border-b border-line px-5 py-2.5 md:grid", cols)}>
        {["Sitio", "Cliente", "Uptime 24 h", "Respuesta", "SSL", "SEO", "Último chequeo"].map((h) => (
          <span key={h} role="columnheader" className="eyebrow">{h}</span>
        ))}
      </div>
      <div className="divide-y divide-line">
        {sites.map((s, i) => (
          <div key={s.id} role="row" className="group relative animate-rise" style={{ animationDelay: `${i * 30}ms` }}>
            <Link
              href={`/sites/${s.id}`}
              className={clsx("grid items-center gap-4 px-5 py-3.5 transition-colors hover:bg-surface-hover/60", cols)}
            >
              <div role="cell" className="flex min-w-0 items-center gap-3">
                <StatusDot status={s.status} />
                <div className="min-w-0">
                  <p className="flex items-center gap-2 truncate text-sm font-medium">
                    {s.name}
                    {s.isWordPress && <Badge className="hidden sm:inline-flex">WP</Badge>}
                  </p>
                  <p className="truncate text-xs text-fg-muted">{hostOf(s.url)}</p>
                </div>
              </div>
              <span role="cell" className="hidden truncate text-sm text-fg-muted md:block">{s.clientName}</span>
              <span role="cell" className={clsx("num hidden text-sm md:block", toneText[uptimeTone(s.uptime24h)])}>{formatUptime(s.uptime24h)}</span>
              <div role="cell" className="hidden items-center md:flex">
                <Sparkline values={s.sparkline} className={s.status === "down" ? "text-down" : "text-brand"} />
              </div>
              <span role="cell" className={clsx("num hidden items-center gap-1 text-sm md:flex", toneText[sslTone(s.sslDaysRemaining)])}>
                <ShieldCheck size={13} className="opacity-70" />{s.sslDaysRemaining ?? "—"}<span className="text-fg-faint">d</span>
              </span>
              <span role="cell" className={clsx("num hidden text-sm md:block", toneText[seoTone(s.seoScore)])}>{s.seoScore ?? "—"}</span>
              <div role="cell" className="text-right md:text-left">
                <p className={clsx("num text-sm", s.status === "down" ? "text-down" : "text-fg")}>{s.status === "down" ? (s.lastStatusCode ? `HTTP ${s.lastStatusCode}` : "Sin respuesta") : formatMs(s.lastResponseMs)}</p>
                <p className="text-[11px] text-fg-faint">{timeAgo(s.lastCheckedAt)}</p>
              </div>
            </Link>
            {actions && <div className="absolute right-3 top-1/2 hidden -translate-y-1/2 gap-1 group-hover:flex group-focus-within:flex">{actions(s)}</div>}
          </div>
        ))}
      </div>
    </div>
  );
}

export function SiteTableSkeleton({ rows = 6 }: { rows?: number }) {
  return (
    <div className="divide-y divide-line">
      {Array.from({ length: rows }, (_, i) => (
        <div key={i} className="flex items-center gap-4 px-5 py-4">
          <Skeleton className="h-2.5 w-2.5 rounded-full" />
          <div className="flex-1 space-y-2">
            <Skeleton className="h-3.5 w-40" />
            <Skeleton className="h-3 w-24" />
          </div>
          <Skeleton className="hidden h-6 w-24 md:block" />
          <Skeleton className="h-4 w-14" />
        </div>
      ))}
    </div>
  );
}
