"use client";

import useSWR from "swr";
import Link from "next/link";
import { Activity, Gauge, ShieldAlert, Timer } from "lucide-react";
import { api } from "@/lib/api";
import { formatMs, formatUptime, uptimeTone } from "@/lib/format";
import { KpiCard, KpiSkeleton } from "@/components/KpiCard";
import { ResponseChart } from "@/components/ResponseChart";
import { UptimeBar } from "@/components/UptimeBar";
import { IncidentList } from "@/components/IncidentList";
import { SiteTable, SiteTableSkeleton } from "@/components/SiteTable";
import { Card, ErrorState, Skeleton } from "@/components/ui";

const REFRESH = { refreshInterval: 30_000 };

export default function DashboardPage() {
  const dash = useSWR("dashboard", api.dashboard, REFRESH);
  const sites = useSWR("sites", api.sites, REFRESH);
  const d = dash.data;

  if (dash.error) return <ErrorState message={dash.error.message} onRetry={() => dash.mutate()} />;

  const headline = !d ? null : d.sitesDown > 0
    ? <><span className="text-down">{d.sitesDown} {d.sitesDown === 1 ? "sitio caído" : "sitios caídos"}</span> · {d.sitesUp} funcionando</>
    : <><span className="text-up">Todo funcionando</span> · {d.sitesUp} sitios en línea</>;

  return (
    <div className="space-y-6">
      <div className="flex flex-wrap items-end justify-between gap-3">
        <div>
          <h1 className="text-xl font-semibold tracking-tight sm:text-2xl">Panorama</h1>
          <p className="mt-1 text-sm text-fg-muted">{headline ?? <Skeleton className="h-4 w-56" />}</p>
        </div>
        <Link href="/sites" className="btn-ghost">Administrar sitios</Link>
      </div>

      <div className="grid grid-cols-2 gap-3 lg:grid-cols-4">
        {!d ? Array.from({ length: 4 }, (_, i) => <KpiSkeleton key={i} />) : (
          <>
            <KpiCard label="Sitios activos" icon={<Activity size={15} />} tone={d.sitesDown ? "down" : "up"}
              value={<>{d.sitesUp}<span className="text-fg-faint">/{d.activeSites}</span></>}
              hint={d.sitesDown ? `${d.sitesDown} con problemas ahora` : "Ninguna caída en curso"} />
            <KpiCard label="Uptime promedio" icon={<Gauge size={15} />} tone={uptimeTone(d.avgUptime30d)} delay={40}
              value={formatUptime(d.avgUptime30d, 2)} hint="Últimos 30 días" />
            <KpiCard label="Tiempo de respuesta" icon={<Timer size={15} />} tone="brand" delay={80}
              value={formatMs(d.avgResponseMs24h)} hint="Promedio de las últimas 24 h" />
            <KpiCard label="SSL por vencer" icon={<ShieldAlert size={15} />} tone={d.sslExpiringSoon ? "warn" : "up"} delay={120}
              value={d.sslExpiringSoon} hint={d.sslExpiringSoon ? "Vencen en menos de 15 días" : "Todos vigentes"} />
          </>
        )}
      </div>

      <div className="grid gap-4 lg:grid-cols-3">
        <Card className="lg:col-span-2" title="Tiempo de respuesta" subtitle="Promedio de todos los sitios en ms, últimas 24 h">
          <div className="px-3 pb-3 pt-4">{d ? <ResponseChart data={d.responseTimes} height={300} /> : <Skeleton className="mx-2 h-[300px]" />}</div>
        </Card>
        <Card title="Incidentes recientes">
          {d ? <IncidentList incidents={d.recentIncidents.slice(0, 5)} /> : <div className="space-y-3 p-5">{[0, 1, 2, 3].map((i) => <Skeleton key={i} className="h-10" />)}</div>}
        </Card>
      </div>

      <Card title="Disponibilidad, últimos 90 días" subtitle="Cada barra es un día. Pasá el cursor para ver el detalle.">
        <div className="px-5 pb-4 pt-8">{d ? <UptimeBar days={d.uptimeDaily} /> : <Skeleton className="h-9" />}</div>
      </Card>

      <Card title="Sitios" subtitle="Primero los que tienen problemas · se actualiza cada 30 s">
        {sites.data ? <SiteTable sites={[...sites.data].sort((a, b) => Number(b.status === "down") - Number(a.status === "down"))} /> : <SiteTableSkeleton />}
      </Card>
    </div>
  );
}
