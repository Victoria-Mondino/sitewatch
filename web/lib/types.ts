// Mirrors the API DTOs (SiteWatch.Core/Dtos)

export type SiteStatus = "up" | "down" | "unknown" | "paused";
export type SeoItemStatus = "Pass" | "Warning" | "Fail";

export interface SiteSummary {
  id: number;
  name: string;
  url: string;
  clientName: string;
  clientSlug: string;
  checkIntervalMinutes: number;
  tags: string[];
  isActive: boolean;
  status: SiteStatus;
  lastStatusCode: number | null;
  lastResponseMs: number | null;
  lastCheckedAt: string | null;
  uptime24h: number | null;
  uptime30d: number | null;
  sslDaysRemaining: number | null;
  seoScore: number | null;
  isWordPress: boolean;
  sparkline: number[];
}

export interface SeoItem {
  key: string;
  label: string;
  status: SeoItemStatus;
  detail: string;
  weight: number;
}

export interface SeoReport {
  score: number;
  title: string | null;
  metaDescription: string | null;
  h1Count: number;
  robots: string | null;
  canonical: string | null;
  totalImages: number;
  imagesWithoutAlt: number;
  items: SeoItem[];
}

export interface Incident {
  id: number;
  siteId: number;
  siteName: string;
  startedAt: string;
  endedAt: string | null;
  durationSeconds: number | null;
  cause: string;
}

export interface SiteDetail {
  summary: SiteSummary;
  uptime7d: number | null;
  avgResponseMs24h: number | null;
  sslExpiresAt: string | null;
  wordPressVersion: string | null;
  seo: SeoReport | null;
  openIncident: Incident | null;
  createdAt: string;
}

export interface ResponseTimePoint {
  time: string;
  avgMs: number;
  maxMs: number;
  checks: number;
}

export interface DailyUptime {
  date: string; // yyyy-mm-dd
  uptime: number | null;
  checks: number;
  downChecks: number;
}

export interface Dashboard {
  totalSites: number;
  activeSites: number;
  sitesUp: number;
  sitesDown: number;
  avgUptime30d: number | null;
  avgResponseMs24h: number | null;
  sslExpiringSoon: number;
  responseTimes: ResponseTimePoint[];
  uptimeDaily: DailyUptime[];
  recentIncidents: Incident[];
}

export interface PublicSiteStatus {
  name: string;
  url: string;
  status: SiteStatus;
  uptime90d: number | null;
  uptimeDaily: DailyUptime[];
}

export interface PublicStatusPage {
  clientName: string;
  clientSlug: string;
  overallStatus: "operational" | "partial_outage" | "major_outage" | "unknown";
  generatedAt: string;
  sites: PublicSiteStatus[];
  incidents: Incident[];
}

export interface Report {
  id: number;
  siteId: number;
  createdAt: string;
  provider: string;
  content: string;
}

export interface CheckResult {
  checkedAt: string;
  isUp: boolean;
  statusCode: number | null;
  responseTimeMs: number;
  error: string | null;
}

export interface SiteInput {
  name: string;
  url: string;
  clientName: string;
  checkIntervalMinutes: 1 | 5 | 15;
  tags: string[];
  isActive: boolean;
}
