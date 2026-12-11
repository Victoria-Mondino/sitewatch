import type { Incident, SiteDetail } from "./types";
import { formatDuration, formatUptime } from "./format";

/**
 * Plain-language client report built from rules (mirrors the API fallback generator).
 * Used in demo mode; the real API uses an LLM when a key is configured.
 */
export function buildRuleBasedReport(detail: SiteDetail, incidents: Incident[]): string {
  const s = detail.summary;
  const problems: string[] = [];
  const tips: string[] = [];
  const good: string[] = [];

  const up30 = s.uptime30d ?? 100;
  if (s.status === "down") {
    problems.push(`**El sitio está caído en este momento.** Los visitantes ven un error (${detail.openIncident?.cause ?? "sin respuesta"}).`);
    tips.push("Contactar al hosting o revisar el servidor de inmediato: cada minuto caído son ventas o consultas perdidas.");
  }
  if (up30 >= 99.9) good.push(`Disponibilidad excelente: ${formatUptime(up30)} en los últimos 30 días.`);
  else if (up30 >= 99) problems.push(`La disponibilidad del último mes fue de ${formatUptime(up30)}. Es aceptable, pero hubo cortes que se notaron.`);
  else {
    problems.push(`La disponibilidad del último mes fue de ${formatUptime(up30)}, por debajo de lo recomendable (99,9%).`);
    tips.push("Evaluar un hosting más estable o un plan con mejor soporte.");
  }

  const recent = incidents.filter((i) => Date.now() - Date.parse(i.startedAt) < 30 * 86_400_000);
  if (recent.length > 0) {
    const total = recent.reduce((a, i) => a + (i.durationSeconds ?? 0), 0);
    problems.push(`Hubo ${recent.length} ${recent.length === 1 ? "corte" : "cortes"} en 30 días, con un total de ${formatDuration(total)} sin servicio.`);
  }

  const ms = detail.avgResponseMs24h ?? s.lastResponseMs ?? 0;
  if (ms > 800) {
    problems.push(`La web tarda en responder (${ms} ms en promedio). Los usuarios lo perciben como lenta.`);
    tips.push("Activar caché de páginas y un CDN, y optimizar imágenes. Una web más rápida vende más y posiciona mejor en Google.");
  } else if (ms > 400) {
    problems.push(`La velocidad es aceptable (${ms} ms en promedio), pero hay margen para mejorar.`);
    tips.push("Activar caché de páginas y optimizar imágenes para bajar el tiempo de respuesta a menos de 400 ms.");
  } else if (ms > 0) good.push(`Buena velocidad de respuesta del servidor (${ms} ms en promedio).`);

  if (s.sslDaysRemaining !== null) {
    if (s.sslDaysRemaining < 15) {
      problems.push(`**El certificado de seguridad (SSL) vence en ${s.sslDaysRemaining} días.** Si vence, el navegador mostrará "sitio no seguro".`);
      tips.push("Renovar el certificado SSL ya, o activar la renovación automática (Let's Encrypt).");
    } else good.push(`Certificado de seguridad vigente por ${s.sslDaysRemaining} días más.`);
  }

  const seo = detail.seo;
  if (seo) {
    const failing = seo.items.filter((i) => i.status !== "Pass");
    if (seo.score >= 85) good.push(`SEO básico en buen estado (puntaje ${seo.score}/100).`);
    else problems.push(`El SEO básico tiene un puntaje de ${seo.score}/100: hay detalles que restan visibilidad en Google.`);
    for (const item of failing) {
      const advice: Record<string, string> = {
        title: "Ajustar el título de la página para que describa el negocio en 50–60 caracteres.",
        description: "Escribir una meta description atractiva (120–160 caracteres): es el texto que aparece en Google.",
        h1: "Dejar un único título principal (H1) por página.",
        robots: "Quitar la etiqueta noindex: hoy le pide a Google que no muestre la página.",
        canonical: "Agregar la URL canónica para evitar contenido duplicado.",
        alt: "Agregar descripciones (alt) a las imágenes: mejora la accesibilidad y el SEO.",
        lang: "Declarar el idioma del sitio (lang=\"es\").",
        viewport: "Configurar la vista para celulares (meta viewport).",
      };
      if (advice[item.key]) tips.push(advice[item.key]);
    }
  }

  if (s.isWordPress) {
    if (detail.wordPressVersion) {
      problems.push(`El sitio muestra públicamente su versión de WordPress (${detail.wordPressVersion}), lo que facilita ataques automatizados.`);
      tips.push("Ocultar la versión de WordPress y mantener núcleo, tema y plugins actualizados.");
    } else good.push("El sitio usa WordPress y no expone su versión públicamente.");
  }

  const verdict =
    s.status === "down" ? "🔴 Requiere atención urgente"
      : problems.length === 0 ? "🟢 Todo en orden"
        : problems.length <= 2 ? "🟡 En buen estado, con mejoras posibles"
          : "🟠 Necesita mejoras";

  const lines = [
    `## Resumen`,
    `**${s.name}** (${s.url}) — ${verdict}.`,
    ``,
    `## Lo que está bien`,
    ...(good.length ? good.map((g) => `- ${g}`) : ["- Todavía no hay suficientes datos."]),
    ``,
    `## Problemas detectados`,
    ...(problems.length ? problems.map((p) => `- ${p}`) : ["- No encontramos problemas importantes."]),
    ``,
    `## Recomendaciones`,
    ...(tips.length ? Array.from(new Set(tips)).map((t) => `- ${t}`) : ["- Seguir monitoreando: el sitio está funcionando muy bien."]),
  ];
  return lines.join("\n");
}
