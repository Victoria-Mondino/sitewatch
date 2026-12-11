import clsx from "clsx";
import { Skeleton, toneText, type Tone } from "./ui";

export function KpiCard({ label, value, hint, tone = "none", icon, delay = 0 }: {
  label: string; value: React.ReactNode; hint?: React.ReactNode; tone?: Tone; icon?: React.ReactNode; delay?: number;
}) {
  return (
    <div className="card animate-rise p-4 sm:p-5" style={{ animationDelay: `${delay}ms` }}>
      <div className="flex items-start justify-between gap-2">
        <p className="eyebrow leading-snug">{label}</p>
        <span className={clsx("hidden opacity-80 sm:inline", toneText[tone])}>{icon}</span>
      </div>
      <p className="num mt-3 whitespace-nowrap text-xl font-medium tracking-tight sm:text-[28px]">{value}</p>
      {hint && <p className="mt-1 text-xs text-fg-muted">{hint}</p>}
    </div>
  );
}

export function KpiSkeleton() {
  return (
    <div className="card p-5">
      <Skeleton className="h-3 w-24" />
      <Skeleton className="mt-4 h-7 w-20" />
      <Skeleton className="mt-2 h-3 w-32" />
    </div>
  );
}
