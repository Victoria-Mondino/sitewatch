using System.Globalization;
using SiteWatch.Core.Interfaces;
using SiteWatch.Infrastructure.Checks;

namespace SiteWatch.Infrastructure.Reports;

/// <summary>Deterministic fallback: always available, never fails. Mirrors web/lib/report.ts.</summary>
public class RuleBasedReportGenerator : IReportGenerator
{
    public string Provider => "rules";
    public bool IsConfigured => true;

    private static readonly Dictionary<string, string> SeoAdvice = new()
    {
        ["title"] = "Ajustar el título de la página para que describa el negocio en 50–60 caracteres.",
        ["description"] = "Escribir una meta description atractiva (120–160 caracteres): es el texto que aparece en Google.",
        ["h1"] = "Dejar un único título principal (H1) por página.",
        ["robots"] = "Quitar la etiqueta noindex: hoy le pide a Google que no muestre la página.",
        ["canonical"] = "Agregar la URL canónica para evitar contenido duplicado.",
        ["alt"] = "Agregar descripciones (alt) a las imágenes: mejora la accesibilidad y el SEO.",
        ["lang"] = "Declarar el idioma del sitio (lang=\"es\").",
        ["viewport"] = "Configurar la vista para celulares (meta viewport)."
    };

    public Task<string> GenerateAsync(ReportContext context, CancellationToken ct = default) => Task.FromResult(Build(context));

    public static string Build(ReportContext ctx)
    {
        var d = ctx.Site;
        var s = d.Summary;
        var good = new List<string>();
        var problems = new List<string>();
        var tips = new List<string>();
        // Spanish decimal comma without culture data (app runs in invariant-globalization mode)
        static string Pct(double v) => v.ToString("0.##", CultureInfo.InvariantCulture).Replace('.', ',') + "%";

        if (s.Status == "down")
        {
            problems.Add($"**El sitio está caído en este momento.** Los visitantes ven un error ({d.OpenIncident?.Cause ?? "sin respuesta"}).");
            tips.Add("Contactar al hosting o revisar el servidor de inmediato: cada minuto caído son ventas o consultas perdidas.");
        }

        var up30 = s.Uptime30d ?? 100;
        if (up30 >= 99.9) good.Add($"Disponibilidad excelente: {Pct(up30)} en los últimos 30 días.");
        else if (up30 >= 99) problems.Add($"La disponibilidad del último mes fue de {Pct(up30)}. Es aceptable, pero hubo cortes que se notaron.");
        else
        {
            problems.Add($"La disponibilidad del último mes fue de {Pct(up30)}, por debajo de lo recomendable (99,9%).");
            tips.Add("Evaluar un hosting más estable o un plan con mejor soporte.");
        }

        if (ctx.Incidents30d.Count > 0)
        {
            var total = ctx.Incidents30d.Sum(i => i.DurationSeconds ?? 0);
            problems.Add($"Hubo {ctx.Incidents30d.Count} {(ctx.Incidents30d.Count == 1 ? "corte" : "cortes")} en 30 días, con un total de {CheckRunner.FormatDuration(total)} sin servicio.");
        }

        var ms = d.AvgResponseMs24h ?? s.LastResponseMs ?? 0;
        if (ms > 800)
        {
            problems.Add($"La web tarda en responder ({ms} ms en promedio). Los usuarios lo perciben como lenta.");
            tips.Add("Activar caché de páginas y un CDN, y optimizar imágenes. Una web más rápida vende más y posiciona mejor en Google.");
        }
        else if (ms > 400)
        {
            problems.Add($"La velocidad es aceptable ({ms} ms en promedio), pero hay margen para mejorar.");
            tips.Add("Activar caché de páginas y optimizar imágenes para bajar el tiempo de respuesta a menos de 400 ms.");
        }
        else if (ms > 0) good.Add($"Buena velocidad de respuesta del servidor ({ms} ms en promedio).");

        if (s.SslDaysRemaining is { } days)
        {
            if (days < 15)
            {
                problems.Add($"**El certificado de seguridad (SSL) vence en {days} días.** Si vence, el navegador mostrará \"sitio no seguro\".");
                tips.Add("Renovar el certificado SSL ya, o activar la renovación automática (Let's Encrypt).");
            }
            else good.Add($"Certificado de seguridad vigente por {days} días más.");
        }

        if (d.Seo is { } seo)
        {
            if (seo.Score >= 85) good.Add($"SEO básico en buen estado (puntaje {seo.Score}/100).");
            else problems.Add($"El SEO básico tiene un puntaje de {seo.Score}/100: hay detalles que restan visibilidad en Google.");
            foreach (var item in seo.Items.Where(i => i.Status != Core.Seo.SeoItemStatus.Pass))
                if (SeoAdvice.TryGetValue(item.Key, out var advice)) tips.Add(advice);
        }

        if (s.IsWordPress)
        {
            if (d.WordPressVersion is not null)
            {
                problems.Add($"El sitio muestra públicamente su versión de WordPress ({d.WordPressVersion}), lo que facilita ataques automatizados.");
                tips.Add("Ocultar la versión de WordPress y mantener núcleo, tema y plugins actualizados.");
            }
            else good.Add("El sitio usa WordPress y no expone su versión públicamente.");
        }

        var verdict = s.Status == "down" ? "🔴 Requiere atención urgente"
            : problems.Count == 0 ? "🟢 Todo en orden"
            : problems.Count <= 2 ? "🟡 En buen estado, con mejoras posibles"
            : "🟠 Necesita mejoras";

        var lines = new List<string> { "## Resumen", $"**{s.Name}** ({s.Url}) — {verdict}.", "", "## Lo que está bien" };
        lines.AddRange(good.Count > 0 ? good.Select(g => $"- {g}") : ["- Todavía no hay suficientes datos."]);
        lines.AddRange(["", "## Problemas detectados"]);
        lines.AddRange(problems.Count > 0 ? problems.Select(p => $"- {p}") : ["- No encontramos problemas importantes."]);
        lines.AddRange(["", "## Recomendaciones"]);
        lines.AddRange(tips.Count > 0 ? tips.Distinct().Select(t => $"- {t}") : ["- Seguir monitoreando: el sitio está funcionando muy bien."]);
        return string.Join('\n', lines);
    }
}
