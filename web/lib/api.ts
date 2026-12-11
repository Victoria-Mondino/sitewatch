import type {
  CheckResult, Dashboard, DailyUptime, Incident, PublicStatusPage, Report,
  ResponseTimePoint, SiteDetail, SiteInput, SiteSummary,
} from "./types";
import { getToken, isDemo, setToken } from "./auth";
import { mockApi } from "./mock";

const BASE = (process.env.NEXT_PUBLIC_API_URL ?? "http://localhost:5080").replace(/\/$/, "");

export class ApiError extends Error {
  constructor(public status: number, message: string, public errors?: Record<string, string[]>) {
    super(message);
  }
}

async function request<T>(path: string, init: RequestInit = {}): Promise<T> {
  const token = getToken();
  let res: Response;
  try {
    res = await fetch(`${BASE}${path}`, {
      ...init,
      headers: {
        "Content-Type": "application/json",
        ...(token ? { Authorization: `Bearer ${token}` } : {}),
        ...init.headers,
      },
    });
  } catch {
    throw new ApiError(0, `No se pudo conectar con la API en ${BASE}. ¿Está corriendo?`);
  }

  if (res.status === 401 && !path.startsWith("/api/auth")) {
    setToken(null);
    if (typeof window !== "undefined" && !window.location.pathname.startsWith("/login")) window.location.href = "/login";
  }
  if (!res.ok) {
    const body = await res.json().catch(() => null);
    throw new ApiError(res.status, body?.detail ?? body?.title ?? `Error ${res.status}`, body?.errors);
  }
  return res.status === 204 ? (undefined as T) : res.json();
}

const json = (body: unknown) => JSON.stringify(body);

/** Single entry point for data: real API or in-memory demo data when NEXT_PUBLIC_DEMO=true. */
export const api = {
  login: (username: string, password: string) =>
    isDemo ? mockApi.login(username) : request<{ token: string; expiresAt: string; username: string }>("/api/auth/login", { method: "POST", body: json({ username, password }) }),
  dashboard: () => (isDemo ? mockApi.dashboard() : request<Dashboard>("/api/dashboard")),
  sites: () => (isDemo ? mockApi.sites() : request<SiteSummary[]>("/api/sites")),
  site: (id: number) => (isDemo ? mockApi.site(id) : request<SiteDetail>(`/api/sites/${id}`)),
  responseTimes: (id: number, hours = 24) =>
    isDemo ? mockApi.responseTimes(id, hours) : request<ResponseTimePoint[]>(`/api/sites/${id}/response-times?hours=${hours}`),
  uptimeDaily: (id: number, days = 90) =>
    isDemo ? mockApi.uptimeDaily(id, days) : request<DailyUptime[]>(`/api/sites/${id}/uptime-daily?days=${days}`),
  incidents: (id: number) => (isDemo ? mockApi.incidents(id) : request<Incident[]>(`/api/sites/${id}/incidents`)),
  checkNow: (id: number) => (isDemo ? mockApi.checkNow(id) : request<CheckResult>(`/api/sites/${id}/check`, { method: "POST" })),
  createSite: (input: SiteInput) => (isDemo ? mockApi.create(input) : request<SiteDetail>("/api/sites", { method: "POST", body: json(input) })),
  updateSite: (id: number, input: SiteInput) =>
    isDemo ? mockApi.update(id, input) : request<SiteDetail>(`/api/sites/${id}`, { method: "PUT", body: json(input) }),
  deleteSite: (id: number) => (isDemo ? mockApi.remove(id) : request<void>(`/api/sites/${id}`, { method: "DELETE" })),
  generateReport: (id: number) => (isDemo ? mockApi.report(id) : request<Report>(`/api/sites/${id}/report`, { method: "POST" })),
  publicStatus: (slug: string) =>
    isDemo ? mockApi.publicStatus(slug) : request<PublicStatusPage>(`/api/public/status/${encodeURIComponent(slug)}`),
};
