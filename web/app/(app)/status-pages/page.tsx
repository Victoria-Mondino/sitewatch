"use client";

import Link from "next/link";
import useSWR from "swr";
import { ExternalLink } from "lucide-react";
import { api } from "@/lib/api";
import { Card, ErrorState, Skeleton, StatusDot } from "@/components/ui";

export default function StatusPagesPage() {
  const { data, error, mutate } = useSWR("sites", api.sites);
  if (error) return <ErrorState message={error.message} onRetry={() => mutate()} />;

  const clients = data
    ? Array.from(
        data.reduce((map, s) => {
          const c = map.get(s.clientSlug) ?? { slug: s.clientSlug, name: s.clientName, total: 0, down: 0 };
          c.total += 1;
          if (s.status === "down") c.down += 1;
          return map.set(s.clientSlug, c);
        }, new Map<string, { slug: string; name: string; total: number; down: number }>()).values(),
      ).sort((a, b) => a.name.localeCompare(b.name))
    : null;

  return (
    <div className="space-y-6">
      <div>
        <h1 className="text-xl font-semibold tracking-tight sm:text-2xl">Páginas de estado</h1>
        <p className="mt-1 text-sm text-fg-muted">Una página pública por cliente para compartir el estado de sus sitios. No requiere iniciar sesión.</p>
      </div>
      <Card>
        <ul className="divide-y divide-line">
          {!clients ? [0, 1, 2].map((i) => <li key={i} className="px-5 py-4"><Skeleton className="h-5 w-64" /></li>) : clients.map((c) => (
            <li key={c.slug}>
              <Link href={`/status/${c.slug}`} target="_blank" className="flex items-center gap-4 px-5 py-4 transition-colors hover:bg-surface-hover/60">
                <StatusDot status={c.down ? "down" : "up"} />
                <div className="min-w-0 flex-1">
                  <p className="text-sm font-medium">{c.name}</p>
                  <p className="num truncate text-xs text-fg-muted">/status/{c.slug}</p>
                </div>
                <span className="text-xs text-fg-muted">{c.total} {c.total === 1 ? "sitio" : "sitios"}</span>
                <ExternalLink size={14} className="text-fg-faint" />
              </Link>
            </li>
          ))}
        </ul>
      </Card>
    </div>
  );
}
