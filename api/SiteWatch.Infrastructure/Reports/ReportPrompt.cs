using System.Text.Json;
using SiteWatch.Core.Interfaces;
using SiteWatch.Infrastructure.Services;

namespace SiteWatch.Infrastructure.Reports;

/// <summary>Shared prompt for LLM providers. Data goes as JSON; tone and format rules in the system prompt.</summary>
public static class ReportPrompt
{
    public const string System = """
        Sos un consultor web que escribe informes para clientes de una agencia. El cliente NO es técnico.
        Escribí en español rioplatense neutro, claro y amable, sin jerga (si usás un término técnico, explicalo en pocas palabras).
        Basate SOLO en los datos recibidos; no inventes métricas ni problemas.
        Formato Markdown, exactamente con estas secciones y en este orden:
        ## Resumen  (1–2 oraciones con un veredicto: 🟢 todo en orden / 🟡 mejoras posibles / 🟠 necesita mejoras / 🔴 urgente)
        ## Lo que está bien  (viñetas)
        ## Problemas detectados  (viñetas, de mayor a menor impacto; resaltá lo urgente con **negrita**)
        ## Recomendaciones  (viñetas accionables, en orden de prioridad, explicando el beneficio para el negocio)
        Máximo 350 palabras. No agregues saludos ni firma.
        """;

    public static string User(ReportContext ctx) =>
        "Datos del monitoreo del sitio (JSON):\n" +
        JsonSerializer.Serialize(new
        {
            sitio = ctx.Site.Summary.Name,
            url = ctx.Site.Summary.Url,
            estadoActual = ctx.Site.Summary.Status,
            incidenteAbierto = ctx.Site.OpenIncident,
            uptime24h = ctx.Site.Summary.Uptime24h,
            uptime7d = ctx.Site.Uptime7d,
            uptime30d = ctx.Site.Summary.Uptime30d,
            respuestaPromedioMs24h = ctx.Site.AvgResponseMs24h,
            sslDiasRestantes = ctx.Site.Summary.SslDaysRemaining,
            wordpress = ctx.Site.Summary.IsWordPress,
            versionWordPressExpuesta = ctx.Site.WordPressVersion,
            seo = ctx.Site.Seo,
            incidentesUltimos30Dias = ctx.Incidents30d.Select(i => new { i.StartedAt, i.DurationSeconds, i.Cause })
        }, Mapping.Json);
}
