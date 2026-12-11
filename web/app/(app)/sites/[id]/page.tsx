"use client";

import { useState } from "react";
import Link from "next/link";
import useSWR from "swr";
import { ArrowLeft, ExternalLink, RefreshCw } from "lucide-react";
import { api } from "@/lib/api";
import { formatDate, formatDuration, formatMs, formatUptime, hostOf, sslTone, timeAgo, uptimeTone } from "@/lib/format";
import { ResponseChart } from "@/components/ResponseChart";
import { UptimeBar } from "@/components/UptimeBar";
import { IncidentList } from "@/components/IncidentList";
import { SeoChecklist } from "@/components/SeoChecklist";
import { ReportPanel } from "@/components/ReportPanel";
import { Badge, Card, ErrorState, Skeleton, StatusDot, statusLabel, toneText } from "@/components/ui";

const ranges = [{ label: "24 h", hours: 24 }, { label: "7 d", hours: 168 }, { label: "30 d", hours: 720 }];

export default function SiteDetailPage({ params }: { params: { id: string } }) {
  const id = Number(params.id);
  const [hours, setHours] = useState(24);
  const [checking, setChecking] = useState(false);
  const site = useSWR(["site", id], () => api.site(id), { refreshInterval: 30_000 });
  const rt = useSWR(["rt", id, hours], () => api.responseTimes(id, hours), { refreshInterval: 60_000, keepPreviousData: true });
  const daily = useSWR(["daily", id], () => api.uptimeDaily(id, 90));
  const incidents = useSWR(["incidents", id], () => api.incidents(id));

  if (site.error) return <ErrorState message={site.error.message} onRetry={() => site.mutate()} />;
  const d = site.data;
  const s = d?.summary;

  const checkNow = async () => {
    setChecking(true);
    try {
      await api.checkNow(id);
      await Promise.all([site.mutate(), rt.mutate(), incidents.mutate()]);
    } finally {
      setChecking(false);
    }
  };

  const stats = d && s ? [
    { label: "Uptime 24 h", value: formatUptime(s.uptime24h), tone: uptimeTone(s.uptime24h) },
    { label: "Uptime 7 d", value: formatUptime(d.uptime7d), tone: uptimeTone(d.uptime7d) },
    { label: "Uptime 30 d", value: formatUptime(s.uptime30d), tone: uptimeTone(s.uptime30d) },
    { label: "Respuesta prom.", value: formatMs(d.avgResponseMs24h), tone: "none" as const },
    { label: "SSL vence en", value: s.sslDaysRemaining === null ? "—" : `${s.sslDaysRemaining} días`, tone: sslTone(s.sslDaysRemaining), hint: d.sslExpiresAt ? formatDate(d.sslExpiresAt, false) : undefined },
  ] : null;

  return (
    <div className="space-y-6">
      <Link href="/sites" className="inline-flex items-center gap-1.5 text-sm text-fg-muted hover:text-fg"><ArrowLeft size={14} />Sitios</Link>

      <header className="flex flex-wrap items-start justify-between gap-4">
        {s ? (
          <div className="min-w-0">
            <div className="flex items-center gap-3">
              <StatusDot status={s.status} />
              <h1 className="truncate text-xl font-semibold tracking-tight sm:text-2xl">{s.name}</h1>
              <Badge tone={s.status === "up" ? "up" : s.status === "down" ? "down" : "none"}>{statusLabel[s.status]}</Badge>
            </div>
            <div className="mt-2 flex flex-wrap items-center gap-x-3 gap-y-1 text-sm text-fg-muted">
              <a href={s.url} target="_blank" rel="noreferrer" className="inline-flex items-center gap-1 hover:text-fg">{hostOf(s.url)}<ExternalLink size={12} /></a>
              <span className="text-fg-faint">·</span>
              <Link href={`/status/${s.clientSlug}`} className="hover:text-fg">{s.clientName}</Link>
              <span className="text-fg-faint">·</span>
              <span>cada {s.checkIntervalMinutes} min</span>
              <span className="text-fg-faint">·</span>
              <span>último chequeo {timeAgo(s.lastCheckedAt)}</span>
              {s.isWordPress && <Badge tone="brand">WordPress {d?.wordPressVersion ?? ""}</Badge>}
              {s.tags.map((t) => <Badge key={t}>#{t}</Badge>)}
            </div>
          </div>
        ) : (
          <div className="space-y-2"><Skeleton className="h-7 w-56" /><Skeleton className="h-4 w-80" /></div>
        )}
        <button className="btn-ghost" onClick={checkNow} disabled={checking || !s}>
          <RefreshCw size={14} className={checking ? "animate-spin" : ""} />{checking ? "Chequeando…" : "Chequear ahora"}
        </button>
      </header>

      {d?.openIncident && (
        <div className="flex flex-wrap items-center gap-x-3 gap-y-1 rounded-xl border border-down/30 bg-down-soft px-4 py-3 text-sm animate-rise">
          <span className="font-medium text-down">Caída en curso</span>
          <span className="text-fg-muted">desde {timeAgo(d.openIncident.startedAt)} · {d.openIncident.cause}</span>
        </div>
      )}

      <div className="grid grid-cols-2 gap-3 sm:grid-cols-3 lg:grid-cols-5">
        {stats ? stats.map((st, i) => (
          <div key={st.label} className="card animate-rise p-4" style={{ animationDelay: `${i * 40}ms` }}>
            <p className="eyebrow">{st.label}</p>
            <p className={`num mt-2 text-xl font-medium ${toneText[st.tone]}`}>{st.value}</p>
            {st.hint && <p className="mt-0.5 text-xs text-fg-faint">{st.hint}</p>}
          </div>
        )) : Array.from({ length: 5 }, (_, i) => <Skeleton key={i} className="h-[84px] rounded-xl" />)}
      </div>

      <Card
        title="Tiempo de respuesta"
        subtitle="Solo chequeos exitosos"
        action={
          <div className="flex rounded-lg border border-line p-0.5" role="group" aria-label="Rango">
            {ranges.map((r) => (
              <button key={r.hours} onClick={() => setHours(r.hours)} aria-pressed={hours === r.hours}
                className={`rounded-md px-2.5 py-1 text-xs transition-colors ${hours === r.hours ? "bg-surface-hover text-fg" : "text-fg-muted hover:text-fg"}`}>
                {r.label}
              </button>
            ))}
          </div>
        }
      >
        <div className="px-3 pb-3 pt-4">{rt.data ? <ResponseChart data={rt.data} height={260} /> : <Skeleton className="mx-2 h-[260px]" />}</div>
      </Card>

      <Card title="Disponibilidad, últimos 90 días">
        <div className="px-5 pb-4 pt-8">{daily.data ? <UptimeBar days={daily.data} /> : <Skeleton className="h-9" />}</div>
      </Card>

      <div className="grid gap-4 lg:grid-cols-2">
        <Card title="Checklist SEO" subtitle="Análisis de la página principal">
          {d ? <SeoChecklist report={d.seo} /> : <Skeleton className="m-5 h-64" />}
        </Card>
        <Card
          title="Historial de incidentes"
          subtitle={incidents.data ? `${incidents.data.length} registrados · ${formatDuration(incidents.data.reduce((a, i) => a + (i.durationSeconds ?? 0), 0))} en total` : undefined}
        >
          {incidents.data ? <IncidentList incidents={incidents.data} showSite={false} empty="Este sitio no tuvo caídas." /> : <Skeleton className="m-5 h-48" />}
        </Card>
      </div>

      <ReportPanel siteId={id} />
    </div>
  );
}
