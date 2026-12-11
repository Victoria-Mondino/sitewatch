import clsx from "clsx";
import type { SiteStatus } from "@/lib/types";

export type Tone = "up" | "warn" | "down" | "none" | "brand";

export const toneText: Record<Tone, string> = {
  up: "text-up",
  warn: "text-warn",
  down: "text-down",
  none: "text-fg-faint",
  brand: "text-brand",
};

const toneBadge: Record<Tone, string> = {
  up: "bg-up-soft text-up",
  warn: "bg-warn-soft text-warn",
  down: "bg-down-soft text-down",
  none: "bg-surface-hover text-fg-muted",
  brand: "bg-brand-soft text-brand",
};

export function Badge({ tone = "none", children, className }: { tone?: Tone; children: React.ReactNode; className?: string }) {
  return (
    <span className={clsx("inline-flex items-center gap-1 rounded-md px-1.5 py-0.5 text-[11px] font-medium", toneBadge[tone], className)}>
      {children}
    </span>
  );
}

const statusTone: Record<SiteStatus, Tone> = { up: "up", down: "down", unknown: "none", paused: "none" };
export const statusLabel: Record<SiteStatus, string> = { up: "Activo", down: "Caído", unknown: "Sin datos", paused: "Pausado" };

/** Live status indicator: pulsing ring while the site is monitored. */
export function StatusDot({ status, size = "md" }: { status: SiteStatus; size?: "sm" | "md" }) {
  const tone = statusTone[status];
  const color = tone === "up" ? "bg-up" : tone === "down" ? "bg-down" : "bg-fg-faint";
  const dim = size === "sm" ? "h-2 w-2" : "h-2.5 w-2.5";
  const live = status === "up" || status === "down";
  return (
    <span className={clsx("relative inline-flex shrink-0", dim)} aria-label={statusLabel[status]} role="img">
      {live && <span className={clsx("absolute inset-0 rounded-full opacity-60 animate-ping", color, status === "down" && "[animation-duration:1s]")} />}
      <span className={clsx("relative inline-flex rounded-full", dim, color)} />
    </span>
  );
}

export function Skeleton({ className }: { className?: string }) {
  return (
    <span className={clsx("relative block overflow-hidden rounded-md bg-surface-hover", className)} aria-hidden>
      <span className="absolute inset-0 -translate-x-full animate-shimmer bg-gradient-to-r from-transparent via-white/[0.04] to-transparent" />
    </span>
  );
}

export function Card({ className, children, title, action, subtitle }: {
  className?: string; children: React.ReactNode; title?: string; subtitle?: string; action?: React.ReactNode;
}) {
  return (
    <section className={clsx("card animate-rise", className)}>
      {title && (
        <header className="flex items-start justify-between gap-4 border-b border-line px-5 py-3.5">
          <div>
            <h2 className="text-sm font-medium">{title}</h2>
            {subtitle && <p className="mt-0.5 text-xs text-fg-muted">{subtitle}</p>}
          </div>
          {action}
        </header>
      )}
      {children}
    </section>
  );
}

export function ErrorState({ message, onRetry }: { message: string; onRetry?: () => void }) {
  return (
    <div className="card flex flex-col items-center gap-3 px-6 py-12 text-center">
      <p className="text-sm text-down">{message}</p>
      {onRetry && <button className="btn-ghost" onClick={onRetry}>Reintentar</button>}
    </div>
  );
}
