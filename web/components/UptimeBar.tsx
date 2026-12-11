"use client";

import clsx from "clsx";
import { useState } from "react";
import type { DailyUptime } from "@/lib/types";
import { formatUptime, uptimeTone } from "@/lib/format";

const barColor = { up: "bg-up", warn: "bg-warn", down: "bg-down", none: "bg-line-strong" } as const;

/**
 * Signature element: one column per day, height encodes nothing, color encodes health.
 * Hover/focus reveals the exact figures for that day.
 */
export function UptimeBar({ days, height = "h-9", showLegend = true }: { days: DailyUptime[]; height?: string; showLegend?: boolean }) {
  const [active, setActive] = useState<number | null>(null);
  const withData = days.filter((d) => d.uptime !== null);
  const total = withData.reduce((a, d) => a + d.checks, 0);
  const down = withData.reduce((a, d) => a + d.downChecks, 0);
  const overall = total ? ((total - down) / total) * 100 : null;
  const hovered = active !== null ? days[active] : null;

  return (
    <div className="relative">
      <div className={clsx("flex min-w-0 items-stretch gap-px sm:gap-[2px]", height)} onMouseLeave={() => setActive(null)} role="list" aria-label="Uptime diario">
        {days.map((d, i) => {
          const tone = uptimeTone(d.uptime);
          return (
            <button
              key={d.date}
              type="button"
              role="listitem"
              aria-label={`${d.date}: ${d.uptime === null ? "sin datos" : formatUptime(d.uptime, 3)}`}
              onMouseEnter={() => setActive(i)}
              onFocus={() => setActive(i)}
              onBlur={() => setActive(null)}
              className={clsx(
                "min-w-0 flex-1 rounded-[1px] sm:rounded-[2px] transition-[transform,opacity] duration-150 focus-visible:outline-offset-1",
                barColor[tone],
                active !== null && active !== i ? "opacity-40" : "opacity-100",
                active === i && "scale-y-[1.18]",
              )}
              style={{ animation: `rise .5s cubic-bezier(.2,.7,.2,1) ${i * 6}ms both` }}
            />
          );
        })}
      </div>

      {hovered && active !== null && (
        <div
          className="pointer-events-none absolute -top-2 z-10 -translate-y-full whitespace-nowrap rounded-lg border border-line-strong bg-surface-raised px-3 py-2 text-xs shadow-xl shadow-black/40"
          style={{ left: `clamp(0px, calc(${((active + 0.5) / days.length) * 100}% - 80px), calc(100% - 160px))` }}
        >
          <p className="text-fg-muted">{new Date(hovered.date + "T12:00:00Z").toLocaleDateString("es-AR", { weekday: "short", day: "numeric", month: "short" })}</p>
          <p className="num mt-0.5 text-sm text-fg">{hovered.uptime === null ? "Sin datos" : formatUptime(hovered.uptime, 3)}</p>
          {hovered.downChecks > 0 && <p className="text-down">≈ {hovered.downChecks * 5} min sin servicio</p>}
        </div>
      )}

      {showLegend && (
        <div className="mt-2.5 flex items-center justify-between text-[11px] text-fg-faint">
          <span>Hace {days.length} días</span>
          <span className="num text-fg-muted">{overall === null ? "—" : `${overall.toFixed(3)}% uptime`}</span>
          <span>Hoy</span>
        </div>
      )}
    </div>
  );
}
