const KEY = "sitewatch.token";

/**
 * Demo mode (simulated data, no login) when:
 * - NEXT_PUBLIC_DEMO=true, or
 * - no API URL is configured at build time (e.g. a plain Vercel deploy), unless NEXT_PUBLIC_DEMO=false.
 */
export function resolveDemo(demo: string | undefined, apiUrl: string | undefined): boolean {
  if (demo === "true") return true;
  if (demo === "false") return false;
  return !apiUrl;
}

export const isDemo = resolveDemo(process.env.NEXT_PUBLIC_DEMO, process.env.NEXT_PUBLIC_API_URL);

export function getToken(): string | null {
  if (typeof window === "undefined") return null;
  try {
    return localStorage.getItem(KEY);
  } catch {
    return null;
  }
}

export function setToken(token: string | null) {
  try {
    if (token) localStorage.setItem(KEY, token);
    else localStorage.removeItem(KEY);
  } catch {
    /* storage unavailable (private mode) */
  }
}
