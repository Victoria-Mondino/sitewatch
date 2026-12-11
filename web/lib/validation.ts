import type { SiteInput } from "./types";

/** Client-side validation mirrors SiteRequest on the API. */
export function validateSite(v: SiteInput): Record<string, string> {
  const e: Record<string, string> = {};
  if (v.name.trim().length < 2) e.name = "Ingresá un nombre de al menos 2 caracteres.";
  try {
    const u = new URL(v.url);
    if (!["http:", "https:"].includes(u.protocol)) e.url = "La URL tiene que empezar con http:// o https://";
  } catch {
    e.url = "Ingresá una URL completa, por ejemplo https://misitio.com";
  }
  if (v.clientName.trim().length < 2) e.clientName = "Indicá a qué cliente pertenece.";
  if (v.tags.length > 10) e.tags = "Máximo 10 etiquetas.";
  return e;
}
