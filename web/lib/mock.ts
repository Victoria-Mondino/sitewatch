/**
 * Deterministic demo data. Everything derives from a seeded PRNG plus the current clock,
 * so values are stable across refreshes but the charts keep moving in real time.
 */
import type {
  CheckResult, Dashboard, DailyUptime, Incident, PublicStatusPage, ResponseTimePoint,
  SeoItem, SeoReport, SiteDetail, SiteInput, SiteSummary,
} from "./types";
import { buildRuleBasedReport } from "./report";

const MIN = 60_000;
const DAY = 86_400_000;

/** mulberry32: tiny, fast, deterministic PRNG. */
export function prng(seed: number) {
  let a = seed >>> 0;
  return () => {
    a = (a + 0x6d2b79f5) >>> 0;
    let t = a;
    t = Math.imul(t ^ (t >>> 15), t | 1);
    t ^= t + Math.imul(t ^ (t >>> 7), t | 61);
    return ((t ^ (t >>> 14)) >>> 0) / 4294967296;
  };
}

interface Outage { daysAgo: number; hour: number; minutes: number; cause: string; open?: boolean }

interface MockSite {
  id: number;
  name: string;
  url: string;
  client: string;
  interval: 1 | 5 | 15;
  tags: string[];
  baseMs: number;
  jitter: number;
  sslDays: number;
  wp: string | null | false; // version, true-without-version (null) or not WP (false)
  seo: Partial<Record<SeoItem["key"], SeoItem["status"]>>;
  outages: Outage[];
  active?: boolean;
  createdDaysAgo?: number;
}

const slug = (s: string) =>
  s.toLowerCase().normalize("NFD").replace(/[̀-ͯ]/g, "").replace(/[^a-z0-9]+/g, "-").replace(/^-|-$/g, "");

let sites: MockSite[] = [
  { id: 1, name: "Wikipedia", url: "https://www.wikipedia.org", client: "Nexo Digital", interval: 5, tags: ["ong", "contenido"], baseMs: 180, jitter: 60, sslDays: 82, wp: false,
    seo: { title: "Warning", canonical: "Warning" }, outages: [{ daysAgo: 41, hour: 3, minutes: 25, cause: "HTTP 503 Service Unavailable" }] },
  { id: 2, name: "MDN Web Docs", url: "https://developer.mozilla.org", client: "Nexo Digital", interval: 15, tags: ["docs", "contenido"], baseMs: 260, jitter: 90, sslDays: 64, wp: false,
    seo: {}, outages: [{ daysAgo: 63, hour: 14, minutes: 12, cause: "Timeout después de 15 s" }, { daysAgo: 9, hour: 2, minutes: 6, cause: "HTTP 502 Bad Gateway" }] },
  { id: 3, name: "GitHub", url: "https://github.com", client: "Estudio Pampa", interval: 1, tags: ["saas", "crítico"], baseMs: 140, jitter: 50, sslDays: 47, wp: false,
    seo: { title: "Warning", description: "Warning" }, outages: [{ daysAgo: 22, hour: 16, minutes: 38, cause: "HTTP 503 Service Unavailable" }] },
  { id: 4, name: "Python.org", url: "https://www.python.org", client: "Estudio Pampa", interval: 5, tags: ["comunidad"], baseMs: 320, jitter: 120, sslDays: 71, wp: false,
    seo: { canonical: "Warning", alt: "Warning" }, outages: [{ daysAgo: 75, hour: 9, minutes: 55, cause: "HTTP 502 Bad Gateway" }, { daysAgo: 34, hour: 21, minutes: 18, cause: "Timeout después de 15 s" }, { daysAgo: 4, hour: 11, minutes: 9, cause: "HTTP 503 Service Unavailable" }] },
  { id: 5, name: "WordPress.org", url: "https://wordpress.org", client: "Kiosco Media", interval: 5, tags: ["wordpress", "cms"], baseMs: 410, jitter: 140, sslDays: 84, wp: "7.3",
    seo: {}, outages: [{ daysAgo: 52, hour: 6, minutes: 30, cause: "HTTP 503 Service Unavailable" }, { daysAgo: 15, hour: 19, minutes: 14, cause: "HTTP 502 Bad Gateway" }] },
  { id: 6, name: "TechCrunch", url: "https://techcrunch.com", client: "Kiosco Media", interval: 15, tags: ["wordpress", "medios"], baseMs: 520, jitter: 180, sslDays: 59, wp: "6.9.12",
    seo: { h1: "Fail" }, outages: [{ daysAgo: 68, hour: 12, minutes: 47, cause: "Timeout después de 15 s" }, { daysAgo: 28, hour: 1, minutes: 22, cause: "HTTP 503 Service Unavailable" }, { daysAgo: 2, hour: 17, minutes: 11, cause: "HTTP 502 Bad Gateway" }] },
  // Fictional client sites (reserved .example domains) to showcase alert states
  { id: 7, name: "Tienda Aurora", url: "https://tienda-aurora.example", client: "Aurora Deco", interval: 1, tags: ["ecommerce", "wordpress"], baseMs: 690, jitter: 260, sslDays: 38, wp: "6.4.2",
    seo: { description: "Fail", alt: "Fail", h1: "Warning", canonical: "Warning" }, outages: [{ daysAgo: 19, hour: 10, minutes: 64, cause: "HTTP 500 Internal Server Error" }, { daysAgo: 0, hour: -1, minutes: 0, cause: "HTTP 500 Internal Server Error", open: true }] },
  { id: 8, name: "Clínica Sur", url: "https://clinicasur.example", client: "Aurora Deco", interval: 5, tags: ["salud", "turnos"], baseMs: 380, jitter: 110, sslDays: 9, wp: null,
    seo: { robots: "Pass", viewport: "Pass", description: "Warning", lang: "Warning" }, outages: [{ daysAgo: 57, hour: 8, minutes: 33, cause: "Timeout después de 15 s" }] },
];
let nextId = 9;

/** Concrete outage windows in absolute time. Open outage started 23 minutes ago. */
function windows(site: MockSite, now = Date.now()) {
  const today = new Date(now);
  today.setUTCHours(0, 0, 0, 0);
  return site.outages.map((o) => {
    if (o.open) return { start: now - 23 * MIN, end: null as number | null, cause: o.cause };
    const start = today.getTime() - o.daysAgo * DAY + o.hour * 3_600_000 + 7 * MIN;
    return { start, end: start + o.minutes * MIN, cause: o.cause };
  });
}

function downMinutes(site: MockSite, from: number, to: number, now = Date.now()) {
  return windows(site, now).reduce((acc, w) => {
    const s = Math.max(w.start, from);
    const e = Math.min(w.end ?? now, to);
    return acc + Math.max(0, e - s) / MIN;
  }, 0);
}

function uptime(site: MockSite, ms: number, now = Date.now()) {
  const from = Math.max(now - ms, now - (site.createdDaysAgo ?? 120) * DAY);
  const total = (now - from) / MIN;
  if (total <= 0) return null;
  return Math.round((1 - downMinutes(site, from, now, now) / total) * 100_000) / 1000;
}

function isDown(site: MockSite, now = Date.now()) {
  return windows(site, now).some((w) => w.end === null);
}

function responseAt(site: MockSite, t: number) {
  const bucket = Math.floor(t / (15 * MIN));
  const r = prng(site.id * 100_003 + bucket);
  const hour = new Date(t).getUTCHours() + new Date(t).getUTCMinutes() / 60;
  const wave = Math.sin(((hour - 6) / 24) * Math.PI * 2) * site.jitter * 0.45;
  const spike = r() < 0.03 ? 300 + r() * 900 : 0;
  return Math.max(40, Math.round(site.baseMs + wave + (r() - 0.4) * site.jitter + spike));
}

const SEO_DEFS: Omit<SeoItem, "status" | "detail">[] = [
  { key: "title", label: "Título (title)", weight: 20 },
  { key: "description", label: "Meta description", weight: 20 },
  { key: "h1", label: "Encabezado H1", weight: 15 },
  { key: "robots", label: "Indexación (robots)", weight: 15 },
  { key: "canonical", label: "URL canónica", weight: 10 },
  { key: "alt", label: "Imágenes con texto alternativo", weight: 10 },
  { key: "lang", label: "Idioma declarado", weight: 5 },
  { key: "viewport", label: "Meta viewport (mobile)", weight: 10 },
];

const SEO_DETAILS: Record<string, Record<SeoItem["status"], string>> = {
  title: { Pass: "Título claro y de largo ideal.", Warning: "El título es demasiado corto o largo (ideal 10–65).", Fail: "La página no tiene título." },
  description: { Pass: "Descripción de 120–160 caracteres.", Warning: "Descripción fuera del largo ideal (50–160).", Fail: "No hay meta description." },
  h1: { Pass: "Un único H1.", Warning: "Hay 3 H1 (lo ideal es uno).", Fail: "No hay ningún H1." },
  robots: { Pass: "Indexable (sin restricciones).", Warning: "Revisar directivas robots.", Fail: "robots=\"noindex\": Google no indexará la página." },
  canonical: { Pass: "Canonical configurada.", Warning: "No hay etiqueta canonical.", Fail: "Canonical apunta a otro dominio." },
  alt: { Pass: "Todas las imágenes tienen alt.", Warning: "3 de 24 imágenes sin atributo alt.", Fail: "14 de 22 imágenes sin atributo alt." },
  lang: { Pass: "lang=\"es\"", Warning: "Falta el atributo lang en <html>.", Fail: "Falta el atributo lang en <html>." },
  viewport: { Pass: "Configurado para móviles.", Warning: "Viewport incompleto.", Fail: "Falta meta viewport: la web puede verse mal en celulares." },
};

function seoReport(site: MockSite): SeoReport {
  const items: SeoItem[] = SEO_DEFS.map((d) => {
    const status = site.seo[d.key] ?? "Pass";
    return { ...d, status, detail: SEO_DETAILS[d.key][status] };
  });
  const total = items.reduce((a, i) => a + i.weight, 0);
  const earned = items.reduce((a, i) => a + (i.status === "Pass" ? i.weight : i.status === "Warning" ? i.weight / 2 : 0), 0);
  const alt = site.seo.alt;
  return {
    score: Math.round((earned * 100) / total),
    title: site.seo.title === "Fail" ? null : `${site.name} — sitio oficial`,
    metaDescription: site.seo.description === "Fail" ? null : `Sitio de ${site.name}.`,
    h1Count: site.seo.h1 === "Fail" ? 0 : site.seo.h1 === "Warning" ? 3 : 1,
    robots: null,
    canonical: site.seo.canonical ? null : site.url + "/",
    totalImages: alt === "Fail" ? 22 : 24,
    imagesWithoutAlt: alt === "Fail" ? 14 : alt === "Warning" ? 3 : 0,
    items,
  };
}

function summary(site: MockSite, now = Date.now()): SiteSummary {
  const active = site.active !== false;
  const down = isDown(site, now);
  const isNew = site.outages.length === 0 && site.createdDaysAgo === 0;
  const last = now - ((now / 1000) % (site.interval * 60)) * 1000;
  return {
    id: site.id,
    name: site.name,
    url: site.url,
    clientName: site.client,
    clientSlug: slug(site.client),
    checkIntervalMinutes: site.interval,
    tags: site.tags,
    isActive: active,
    status: !active ? "paused" : down ? "down" : "up",
    lastStatusCode: down ? 500 : 200,
    lastResponseMs: down ? 1840 : responseAt(site, now),
    lastCheckedAt: new Date(last).toISOString(),
    uptime24h: isNew ? 100 : uptime(site, DAY, now),
    uptime30d: isNew ? 100 : uptime(site, 30 * DAY, now),
    sslDaysRemaining: site.sslDays,
    seoScore: seoReport(site).score,
    isWordPress: site.wp !== false,
    sparkline: Array.from({ length: 24 }, (_, i) => responseAt(site, now - (23 - i) * 3_600_000)),
  };
}

function incidents(site: MockSite, now = Date.now()): Incident[] {
  return windows(site, now)
    .map((w, i) => ({
      id: site.id * 100 + i,
      siteId: site.id,
      siteName: site.name,
      startedAt: new Date(w.start).toISOString(),
      endedAt: w.end ? new Date(w.end).toISOString() : null,
      durationSeconds: w.end ? Math.round((w.end - w.start) / 1000) : null,
      cause: w.cause,
    }))
    .sort((a, b) => b.startedAt.localeCompare(a.startedAt));
}

function daily(list: MockSite[], days: number, now = Date.now()): DailyUptime[] {
  const today = new Date(now);
  today.setUTCHours(0, 0, 0, 0);
  return Array.from({ length: days }, (_, i) => {
    const start = today.getTime() - (days - 1 - i) * DAY;
    const end = Math.min(start + DAY, now);
    const eligible = list.filter((s) => start >= now - (s.createdDaysAgo ?? 120) * DAY);
    const minutes = ((end - start) / MIN) * eligible.length;
    const down = eligible.reduce((a, s) => a + downMinutes(s, start, end, now), 0);
    return {
      date: new Date(start).toISOString().slice(0, 10),
      uptime: minutes > 0 ? Math.round((1 - down / minutes) * 100_000) / 1000 : null,
      checks: Math.round(minutes / 5),
      downChecks: Math.round(down / 5),
    };
  });
}

function series(list: MockSite[], hours: number, now = Date.now()): ResponseTimePoint[] {
  const step = hours <= 24 ? 15 * MIN : 60 * MIN;
  const count = Math.floor((hours * 60 * MIN) / step);
  const end = Math.floor(now / step) * step;
  return Array.from({ length: count }, (_, i) => {
    const t = end - (count - 1 - i) * step;
    const values = list.map((s) => responseAt(s, t));
    return {
      time: new Date(t).toISOString(),
      avgMs: Math.round(values.reduce((a, v) => a + v, 0) / values.length),
      maxMs: Math.max(...values),
      checks: values.length,
    };
  });
}

const delay = <T,>(value: T, ms = 350) => new Promise<T>((r) => setTimeout(() => r(structuredClone(value)), ms));
const find = (id: number) => {
  const s = sites.find((x) => x.id === id);
  if (!s) throw new Error("Sitio no encontrado");
  return s;
};
const activeSites = () => sites.filter((s) => s.active !== false);

export const mockApi = {
  login: (username: string) =>
    delay({ token: "demo-token", expiresAt: new Date(Date.now() + DAY).toISOString(), username }),

  dashboard: (): Promise<Dashboard> => {
    const now = Date.now();
    const act = activeSites();
    const sums = act.map((s) => summary(s, now));
    const up30 = sums.map((s) => s.uptime30d).filter((v): v is number => v !== null);
    const rt = series(act, 24, now);
    return delay({
      totalSites: sites.length,
      activeSites: act.length,
      sitesUp: sums.filter((s) => s.status === "up").length,
      sitesDown: sums.filter((s) => s.status === "down").length,
      avgUptime30d: up30.length ? Math.round((up30.reduce((a, v) => a + v, 0) / up30.length) * 1000) / 1000 : null,
      avgResponseMs24h: Math.round(rt.reduce((a, p) => a + p.avgMs, 0) / rt.length),
      sslExpiringSoon: act.filter((s) => s.sslDays < 15).length,
      responseTimes: rt,
      uptimeDaily: daily(act, 90, now),
      recentIncidents: act.flatMap((s) => incidents(s, now)).sort((a, b) => b.startedAt.localeCompare(a.startedAt)).slice(0, 8),
    });
  },

  sites: () => delay(sites.map((s) => summary(s)).sort((a, b) => a.name.localeCompare(b.name))),

  site: async (id: number): Promise<SiteDetail> => {
    const s = find(id);
    const sum = summary(s);
    const inc = incidents(s);
    return delay({
      summary: sum,
      uptime7d: sum.uptime24h === 100 && s.createdDaysAgo === 0 ? 100 : uptime(s, 7 * DAY),
      avgResponseMs24h: Math.round(sum.sparkline.reduce((a, v) => a + v, 0) / sum.sparkline.length),
      sslExpiresAt: new Date(Date.now() + s.sslDays * DAY).toISOString(),
      wordPressVersion: typeof s.wp === "string" ? s.wp : null,
      seo: seoReport(s),
      openIncident: inc.find((i) => i.endedAt === null) ?? null,
      createdAt: new Date(Date.now() - (s.createdDaysAgo ?? 120) * DAY).toISOString(),
    });
  },

  responseTimes: async (id: number, hours: number) => delay(series([find(id)], hours)),
  uptimeDaily: async (id: number, days: number) => delay(daily([find(id)], days)),
  incidents: async (id: number) => delay(incidents(find(id))),

  checkNow: async (id: number): Promise<CheckResult> => {
    const s = find(id);
    const down = isDown(s);
    return delay({ checkedAt: new Date().toISOString(), isUp: !down, statusCode: down ? 500 : 200, responseTimeMs: down ? 1840 : responseAt(s, Date.now()), error: down ? "HTTP 500 Internal Server Error" : null }, 900);
  },

  create: (input: SiteInput) => {
    const site: MockSite = {
      id: nextId++, name: input.name, url: input.url, client: input.clientName, interval: input.checkIntervalMinutes,
      tags: input.tags, baseMs: 200 + Math.round(Math.random() * 300), jitter: 80, sslDays: 60 + Math.round(Math.random() * 30),
      wp: false, seo: { canonical: "Warning" }, outages: [], active: input.isActive, createdDaysAgo: 0,
    };
    sites = [...sites, site];
    return mockApi.site(site.id);
  },

  update: async (id: number, input: SiteInput) => {
    const s = find(id);
    Object.assign(s, { name: input.name, url: input.url, client: input.clientName, interval: input.checkIntervalMinutes, tags: input.tags, active: input.isActive });
    return mockApi.site(id);
  },

  remove: async (id: number) => {
    sites = sites.filter((s) => s.id !== id);
    return delay(undefined, 250);
  },

  report: async (id: number) => {
    const detail = await mockApi.site(id);
    const inc = incidents(find(id));
    return delay({ id: Date.now(), siteId: id, createdAt: new Date().toISOString(), provider: "rules", content: buildRuleBasedReport(detail, inc) }, 1400);
  },

  publicStatus: (clientSlug: string): Promise<PublicStatusPage> => {
    const now = Date.now();
    const list = activeSites().filter((s) => slug(s.client) === clientSlug);
    if (list.length === 0) return Promise.reject(new Error("Cliente no encontrado"));
    const pub = list.map((s) => ({
      name: s.name, url: s.url, status: summary(s, now).status,
      uptime90d: uptime(s, 90 * DAY, now), uptimeDaily: daily([s], 90, now),
    }));
    const downCount = pub.filter((p) => p.status === "down").length;
    return delay({
      clientName: list[0].client,
      clientSlug,
      overallStatus: downCount === 0 ? "operational" : downCount === pub.length ? "major_outage" : "partial_outage",
      generatedAt: new Date(now).toISOString(),
      sites: pub,
      incidents: list.flatMap((s) => incidents(s, now)).filter((i) => now - Date.parse(i.startedAt) < 30 * DAY),
    });
  },

  clients: () => delay(Array.from(new Map(sites.map((s) => [slug(s.client), s.client])).entries()).map(([slugValue, name]) => ({ slug: slugValue, name }))),
};
