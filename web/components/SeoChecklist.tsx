import { Check, TriangleAlert, X } from "lucide-react";
import type { SeoReport } from "@/lib/types";
import { seoTone } from "@/lib/format";

const ringColor = { up: "#3DD68C", warn: "#F5A524", down: "#F2555A", none: "#2A2F3A" } as const;

export function ScoreRing({ score, size = 84 }: { score: number | null; size?: number }) {
  const r = (size - 8) / 2;
  const c = 2 * Math.PI * r;
  const value = score ?? 0;
  return (
    <div className="relative shrink-0" style={{ width: size, height: size }}>
      <svg width={size} height={size} className="-rotate-90" aria-hidden>
        <circle cx={size / 2} cy={size / 2} r={r} stroke="#1F232B" strokeWidth={6} fill="none" />
        <circle
          cx={size / 2} cy={size / 2} r={r} fill="none" strokeWidth={6} strokeLinecap="round"
          stroke={ringColor[seoTone(score)]} strokeDasharray={c} strokeDashoffset={c * (1 - value / 100)}
          style={{ transition: "stroke-dashoffset 900ms cubic-bezier(.2,.7,.2,1)" }}
        />
      </svg>
      <div className="absolute inset-0 flex flex-col items-center justify-center">
        <span className="num text-xl font-medium">{score ?? "—"}</span>
        <span className="text-[10px] text-fg-faint">/ 100</span>
      </div>
    </div>
  );
}

const icon = {
  Pass: <Check size={14} className="text-up" />,
  Warning: <TriangleAlert size={14} className="text-warn" />,
  Fail: <X size={14} className="text-down" />,
};

export function SeoChecklist({ report }: { report: SeoReport | null }) {
  if (!report) return <p className="px-5 py-8 text-center text-sm text-fg-muted">El análisis SEO aparece después del primer chequeo exitoso.</p>;
  const passed = report.items.filter((i) => i.status === "Pass").length;
  return (
    <div>
      <div className="flex items-center gap-5 px-5 py-4">
        <ScoreRing score={report.score} />
        <div className="min-w-0">
          <p className="text-sm">{passed} de {report.items.length} controles aprobados</p>
          {report.title && <p className="mt-1 truncate text-xs text-fg-muted" title={report.title}>“{report.title}”</p>}
          <p className="mt-1 text-xs text-fg-faint">{report.totalImages} imágenes · {report.imagesWithoutAlt} sin alt · {report.h1Count} H1</p>
        </div>
      </div>
      <ul className="divide-y divide-line border-t border-line">
        {report.items.map((item) => (
          <li key={item.key} className="flex items-start gap-3 px-5 py-2.5">
            <span className="mt-0.5">{icon[item.status]}</span>
            <div className="min-w-0 flex-1">
              <p className="text-sm">{item.label}</p>
              <p className="truncate text-xs text-fg-muted" title={item.detail}>{item.detail}</p>
            </div>
            <span className="num text-[11px] text-fg-faint">{item.weight} pts</span>
          </li>
        ))}
      </ul>
    </div>
  );
}
