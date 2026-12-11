"use client";

import { useState } from "react";
import { Copy, FileText, Sparkles } from "lucide-react";
import { api } from "@/lib/api";
import type { Report } from "@/lib/types";
import { Markdown } from "./Markdown";
import { Skeleton } from "./ui";

const providerLabel: Record<string, string> = { anthropic: "Claude (Anthropic)", openai: "OpenAI", rules: "Motor de reglas" };

export function ReportPanel({ siteId }: { siteId: number }) {
  const [report, setReport] = useState<Report | null>(null);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [copied, setCopied] = useState(false);

  const generate = async () => {
    setLoading(true);
    setError(null);
    try {
      setReport(await api.generateReport(siteId));
    } catch (e) {
      setError(e instanceof Error ? e.message : "No se pudo generar el informe.");
    } finally {
      setLoading(false);
    }
  };

  const copy = async () => {
    if (!report) return;
    await navigator.clipboard.writeText(report.content);
    setCopied(true);
    setTimeout(() => setCopied(false), 1600);
  };

  return (
    <section className="card animate-rise overflow-hidden">
      <header className="flex flex-wrap items-center justify-between gap-3 border-b border-line px-5 py-3.5">
        <div>
          <h2 className="flex items-center gap-2 text-sm font-medium"><Sparkles size={14} className="text-brand" />Informe para el cliente</h2>
          <p className="mt-0.5 text-xs text-fg-muted">Lenguaje simple, con problemas y recomendaciones, listo para enviar.</p>
        </div>
        <div className="flex gap-2">
          {report && <button className="btn-ghost" onClick={copy}><Copy size={14} />{copied ? "Copiado" : "Copiar"}</button>}
          <button className="btn-primary" onClick={generate} disabled={loading}>
            <FileText size={14} />{loading ? "Generando…" : report ? "Generar de nuevo" : "Generar informe"}
          </button>
        </div>
      </header>
      <div className="px-5 py-5">
        {loading && (
          <div className="space-y-3" aria-live="polite" aria-label="Generando informe">
            <Skeleton className="h-3 w-24" /><Skeleton className="h-3.5 w-full" /><Skeleton className="h-3.5 w-5/6" />
            <Skeleton className="mt-5 h-3 w-32" /><Skeleton className="h-3.5 w-4/6" /><Skeleton className="h-3.5 w-3/4" />
          </div>
        )}
        {!loading && error && <p className="text-sm text-down">{error}</p>}
        {!loading && !error && report && (
          <>
            <Markdown source={report.content} />
            <p className="mt-4 border-t border-line pt-3 text-[11px] text-fg-faint">
              Generado con {providerLabel[report.provider] ?? report.provider} · {new Date(report.createdAt).toLocaleString("es-AR")}
            </p>
          </>
        )}
        {!loading && !error && !report && (
          <p className="text-sm text-fg-muted">Resume disponibilidad, velocidad, SSL, SEO y seguridad de WordPress en un texto que tu cliente entiende sin conocimientos técnicos.</p>
        )}
      </div>
    </section>
  );
}
