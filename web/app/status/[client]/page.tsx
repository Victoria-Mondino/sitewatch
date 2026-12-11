"use client";

import useSWR from "swr";
import { api } from "@/lib/api";
import type { PublicStatusPage } from "@/lib/types";
import { formatDate, formatDuration, formatUptime, hostOf } from "@/lib/format";
import { UptimeBar } from "@/components/UptimeBar";
import { Logo } from "@/components/Logo";
import { Skeleton, StatusDot } from "@/components/ui";

const overall: Record<PublicStatusPage["overallStatus"], { text: string; cls: string; dot: "up" | "down" | "unknown" }> = {
  operational: { text: "Todos los sistemas funcionan con normalidad", cls: "border-up/30 bg-up-soft text-up", dot: "up" },
  partial_outage: { text: "Algunos servicios tienen problemas", cls: "border-warn/30 bg-warn-soft text-warn", dot: "down" },
  major_outage: { text: "Interrupción general del servicio", cls: "border-down/30 bg-down-soft text-down", dot: "down" },
  unknown: { text: "Sin datos de monitoreo todavía", cls: "border-line bg-surface text-fg-muted", dot: "unknown" },
};

export default function PublicStatus({ params }: { params: { client: string } }) {
  const { data, error } = useSWR(["public", params.client], () => api.publicStatus(params.client), { refreshInterval: 60_000 });

  return (
    <main className="mx-auto max-w-3xl px-4 py-10 sm:py-16">
      <header className="flex items-center justify-between">
        <div>
          <p className="eyebrow">Estado del servicio</p>
          <h1 className="mt-1 text-2xl font-semibold tracking-tight sm:text-3xl">{data?.clientName ?? (error ? "No encontrado" : <Skeleton className="h-8 w-48" />)}</h1>
        </div>
      </header>

      {error && <p className="mt-10 text-sm text-fg-muted">No existe una página de estado para “{params.client}”.</p>}

      {data && (
        <>
          <div className={`mt-8 flex items-center gap-3 rounded-xl border px-5 py-4 animate-rise ${overall[data.overallStatus].cls}`}>
            <StatusDot status={overall[data.overallStatus].dot} />
            <p className="text-sm font-medium sm:text-base">{overall[data.overallStatus].text}</p>
          </div>

          <section className="card mt-6 divide-y divide-line">
            {data.sites.map((s, i) => (
              <div key={s.url} className="animate-rise px-5 py-5" style={{ animationDelay: `${i * 60}ms` }}>
                <div className="mb-8 flex items-center justify-between gap-3">
                  <div className="flex min-w-0 items-center gap-3">
                    <StatusDot status={s.status} size="sm" />
                    <div className="min-w-0">
                      <p className="truncate text-sm font-medium">{s.name}</p>
                      <p className="truncate text-xs text-fg-muted">{hostOf(s.url)}</p>
                    </div>
                  </div>
                  <span className={`text-xs ${s.status === "down" ? "text-down" : "text-up"}`}>{s.status === "down" ? "Con problemas" : "Operativo"}</span>
                </div>
                <UptimeBar days={s.uptimeDaily} height="h-8" />
              </div>
            ))}
          </section>

          <section className="mt-10">
            <h2 className="text-sm font-medium">Incidentes de los últimos 30 días</h2>
            {data.incidents.length === 0 ? (
              <p className="mt-3 text-sm text-fg-muted">No hubo incidentes.</p>
            ) : (
              <ol className="mt-4 space-y-4 border-l border-line pl-5">
                {data.incidents.map((i) => (
                  <li key={i.id} className="relative">
                    <span className={`absolute -left-[23.5px] top-1.5 h-2 w-2 rounded-full ${i.endedAt ? "bg-fg-faint" : "bg-down"}`} />
                    <p className="text-sm"><span className="font-medium">{i.siteName}</span> — {i.endedAt ? "resuelto" : "en curso"}</p>
                    <p className="text-xs text-fg-muted">{formatDate(i.startedAt)} · {i.endedAt ? `duración ${formatDuration(i.durationSeconds)}` : "investigando"}</p>
                  </li>
                ))}
              </ol>
            )}
          </section>

          <footer className="mt-14 flex items-center justify-between border-t border-line pt-5 text-xs text-fg-faint">
            <span>Actualizado {formatDate(data.generatedAt)} · uptime 90 d {formatUptime(data.sites.length ? data.sites.reduce((a, s) => a + (s.uptime90d ?? 100), 0) / data.sites.length : null)}</span>
            <span className="flex items-center gap-1.5">Monitoreado con <Logo className="text-fg-muted" /></span>
          </footer>
        </>
      )}
    </main>
  );
}
