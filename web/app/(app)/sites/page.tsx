"use client";

import { useMemo, useState } from "react";
import useSWR from "swr";
import { Pencil, Plus, Search, Trash2 } from "lucide-react";
import { api } from "@/lib/api";
import type { SiteSummary } from "@/lib/types";
import { SiteTable, SiteTableSkeleton } from "@/components/SiteTable";
import { SiteFormModal } from "@/components/SiteFormModal";
import { Card, ErrorState } from "@/components/ui";

export default function SitesPage() {
  const { data, error, mutate } = useSWR("sites", api.sites, { refreshInterval: 30_000 });
  const [query, setQuery] = useState("");
  const [editing, setEditing] = useState<SiteSummary | "new" | null>(null);

  const filtered = useMemo(() => {
    const q = query.trim().toLowerCase();
    if (!data || !q) return data;
    return data.filter((s) => [s.name, s.url, s.clientName, ...s.tags].some((v) => v.toLowerCase().includes(q)));
  }, [data, query]);

  const remove = async (site: SiteSummary) => {
    if (!confirm(`¿Eliminar "${site.name}"? Se borra también su historial de chequeos.`)) return;
    await api.deleteSite(site.id);
    mutate();
  };

  const iconBtn = "rounded-md border border-line bg-surface p-1.5 text-fg-muted hover:text-fg";

  return (
    <div className="space-y-6">
      <div className="flex flex-wrap items-end justify-between gap-3">
        <div>
          <h1 className="text-xl font-semibold tracking-tight sm:text-2xl">Sitios</h1>
          <p className="mt-1 text-sm text-fg-muted">{data ? `${data.length} sitios monitoreados` : "Cargando…"}</p>
        </div>
        <button className="btn-primary" onClick={() => setEditing("new")}><Plus size={15} />Agregar sitio</button>
      </div>

      <div className="relative max-w-sm">
        <Search size={15} className="pointer-events-none absolute left-3 top-1/2 -translate-y-1/2 text-fg-faint" />
        <input className="input pl-9" placeholder="Buscar por nombre, cliente o etiqueta" value={query} onChange={(e) => setQuery(e.target.value)} aria-label="Buscar sitios" />
      </div>

      {error ? <ErrorState message={error.message} onRetry={() => mutate()} /> : (
        <Card>
          {!filtered ? <SiteTableSkeleton /> : filtered.length === 0 ? (
            <div className="px-6 py-14 text-center">
              <p className="text-sm text-fg-muted">{query ? `Ningún sitio coincide con “${query}”.` : "Todavía no hay sitios."}</p>
              {!query && <button className="btn-primary mt-4" onClick={() => setEditing("new")}><Plus size={15} />Agregar el primero</button>}
            </div>
          ) : (
            <SiteTable
              sites={filtered}
              actions={(s) => (
                <>
                  <button className={iconBtn} onClick={() => setEditing(s)} aria-label={`Editar ${s.name}`}><Pencil size={14} /></button>
                  <button className={`${iconBtn} hover:text-down`} onClick={() => remove(s)} aria-label={`Eliminar ${s.name}`}><Trash2 size={14} /></button>
                </>
              )}
            />
          )}
        </Card>
      )}

      {editing && (
        <SiteFormModal
          site={editing === "new" ? undefined : editing}
          onClose={() => setEditing(null)}
          onSaved={() => { setEditing(null); mutate(); }}
        />
      )}
    </div>
  );
}
