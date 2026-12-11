export function formatUptime(value: number | null | undefined, digits = 2): string {
  if (value === null || value === undefined) return "—";
  if (value === 100) return "100%";
  return `${value.toFixed(digits)}%`;
}

export function formatMs(value: number | null | undefined): string {
  if (value === null || value === undefined) return "—";
  return value >= 1000 ? `${(value / 1000).toFixed(2)} s` : `${Math.round(value)} ms`;
}

export function formatDuration(seconds: number | null | undefined): string {
  if (seconds === null || seconds === undefined) return "en curso";
  if (seconds < 60) return `${seconds} s`;
  const minutes = Math.floor(seconds / 60);
  if (minutes < 60) return `${minutes} min`;
  const hours = Math.floor(minutes / 60);
  const rest = minutes % 60;
  if (hours < 24) return rest ? `${hours} h ${rest} min` : `${hours} h`;
  return `${Math.floor(hours / 24)} d ${hours % 24} h`;
}

const rtf = new Intl.RelativeTimeFormat("es", { numeric: "auto" });

export function timeAgo(iso: string | null | undefined, now: Date = new Date()): string {
  if (!iso) return "nunca";
  const diff = (new Date(iso).getTime() - now.getTime()) / 1000;
  const abs = Math.abs(diff);
  if (abs < 45) return "recién";
  if (abs < 3600) return rtf.format(Math.round(diff / 60), "minute");
  if (abs < 86400) return rtf.format(Math.round(diff / 3600), "hour");
  return rtf.format(Math.round(diff / 86400), "day");
}

export function formatDate(iso: string, withTime = true): string {
  return new Intl.DateTimeFormat("es-AR", {
    day: "2-digit",
    month: "short",
    ...(withTime ? { hour: "2-digit", minute: "2-digit" } : {}),
  }).format(new Date(iso));
}

/** Color bucket for uptime values, shared by bars, badges and KPIs. */
export function uptimeTone(value: number | null | undefined): "up" | "warn" | "down" | "none" {
  if (value === null || value === undefined) return "none";
  if (value >= 99.5) return "up";
  if (value >= 97) return "warn";
  return "down";
}

export function sslTone(days: number | null | undefined): "up" | "warn" | "down" | "none" {
  if (days === null || days === undefined) return "none";
  if (days < 7) return "down";
  if (days < 15) return "warn";
  return "up";
}

export function seoTone(score: number | null | undefined): "up" | "warn" | "down" | "none" {
  if (score === null || score === undefined) return "none";
  if (score >= 85) return "up";
  if (score >= 60) return "warn";
  return "down";
}

export function hostOf(url: string): string {
  try {
    return new URL(url).host.replace(/^www\./, "");
  } catch {
    return url;
  }
}
