"use client";

import { Area, AreaChart, CartesianGrid, ResponsiveContainer, Tooltip, XAxis, YAxis } from "recharts";
import type { ResponseTimePoint } from "@/lib/types";
import { formatMs } from "@/lib/format";

function ChartTooltip({ active, payload }: { active?: boolean; payload?: { payload: ResponseTimePoint }[] }) {
  if (!active || !payload?.length) return null;
  const p = payload[0].payload;
  return (
    <div className="rounded-lg border border-line-strong bg-surface-raised px-3 py-2 text-xs shadow-xl shadow-black/40">
      <p className="text-fg-muted">{new Date(p.time).toLocaleString("es-AR", { day: "2-digit", month: "short", hour: "2-digit", minute: "2-digit" })}</p>
      <p className="num mt-1 text-sm text-fg">{formatMs(p.avgMs)} <span className="text-fg-faint">prom.</span></p>
      <p className="num text-fg-muted">{formatMs(p.maxMs)} máx.</p>
    </div>
  );
}

const prefersReducedMotion = () =>
  typeof window !== "undefined" && window.matchMedia?.("(prefers-reduced-motion: reduce)").matches;

export function ResponseChart({ data, height = 240 }: { data: ResponseTimePoint[]; height?: number }) {
  const hours = data.length > 1 ? (Date.parse(data[data.length - 1].time) - Date.parse(data[0].time)) / 3_600_000 : 0;
  const tick = (iso: string) =>
    new Date(iso).toLocaleString("es-AR", hours > 30 ? { day: "2-digit", month: "short" } : { hour: "2-digit", minute: "2-digit" });

  return (
    <div style={{ height }} className="w-full">
      <ResponsiveContainer>
        <AreaChart data={data} margin={{ top: 8, right: 8, bottom: 0, left: -12 }}>
          <defs>
            <linearGradient id="rt-fill" x1="0" y1="0" x2="0" y2="1">
              <stop offset="0%" stopColor="#8B9DFF" stopOpacity={0.35} />
              <stop offset="100%" stopColor="#8B9DFF" stopOpacity={0} />
            </linearGradient>
          </defs>
          <CartesianGrid stroke="#1F232B" vertical={false} />
          <XAxis dataKey="time" tickFormatter={tick} stroke="#5B6170" fontSize={11} tickLine={false} axisLine={false} minTickGap={48} />
          <YAxis stroke="#5B6170" fontSize={11} tickLine={false} axisLine={false} width={44} tickFormatter={(v: number) => (v >= 1000 ? `${(v / 1000).toFixed(1)}s` : `${v}`)} />
          <Tooltip content={<ChartTooltip />} cursor={{ stroke: "#2A2F3A" }} />
          <Area type="monotone" dataKey="avgMs" stroke="#8B9DFF" strokeWidth={1.6} fill="url(#rt-fill)" animationDuration={700} isAnimationActive={!prefersReducedMotion()} />
        </AreaChart>
      </ResponsiveContainer>
    </div>
  );
}
