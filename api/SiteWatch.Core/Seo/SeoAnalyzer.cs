using AngleSharp.Html.Parser;

namespace SiteWatch.Core.Seo;

/// <summary>Pure HTML -> SeoReport analysis. No I/O, fully unit-testable.</summary>
public static class SeoAnalyzer
{
    public static SeoReport Analyze(string html)
    {
        var doc = new HtmlParser().ParseDocument(html ?? string.Empty);
        var report = new SeoReport
        {
            Title = Clean(doc.QuerySelector("head > title")?.TextContent ?? doc.Title),
            MetaDescription = Clean(doc.QuerySelector("meta[name='description' i]")?.GetAttribute("content")),
            H1Count = doc.QuerySelectorAll("h1").Length,
            Robots = Clean(doc.QuerySelector("meta[name='robots' i]")?.GetAttribute("content")),
            Canonical = Clean(doc.QuerySelector("link[rel='canonical' i]")?.GetAttribute("href"))
        };

        var images = doc.QuerySelectorAll("img");
        report.TotalImages = images.Length;
        // Decorative images with alt="" are valid; only a missing attribute counts.
        report.ImagesWithoutAlt = images.Count(i => !i.HasAttribute("alt"));

        report.Items.Add(EvaluateTitle(report.Title));
        report.Items.Add(EvaluateDescription(report.MetaDescription));
        report.Items.Add(EvaluateH1(report.H1Count));
        report.Items.Add(EvaluateRobots(report.Robots));
        report.Items.Add(new SeoItem("canonical", "URL canónica",
            report.Canonical is null ? SeoItemStatus.Warning : SeoItemStatus.Pass,
            report.Canonical is null ? "No hay etiqueta canonical." : report.Canonical, 10));
        report.Items.Add(EvaluateImages(report.TotalImages, report.ImagesWithoutAlt));

        var lang = doc.DocumentElement?.GetAttribute("lang");
        report.Items.Add(new SeoItem("lang", "Idioma declarado",
            string.IsNullOrWhiteSpace(lang) ? SeoItemStatus.Warning : SeoItemStatus.Pass,
            string.IsNullOrWhiteSpace(lang) ? "Falta el atributo lang en <html>." : $"lang=\"{lang}\"", 5));

        var viewport = doc.QuerySelector("meta[name='viewport' i]") is not null;
        report.Items.Add(new SeoItem("viewport", "Meta viewport (mobile)",
            viewport ? SeoItemStatus.Pass : SeoItemStatus.Fail,
            viewport ? "Configurado para móviles." : "Falta meta viewport: la web puede verse mal en celulares.", 10));

        report.Score = CalculateScore(report.Items);
        return report;
    }

    /// <summary>Pass = full weight, Warning = half, Fail = zero.</summary>
    public static int CalculateScore(IEnumerable<SeoItem> items)
    {
        var list = items.ToList();
        var total = list.Sum(i => i.Weight);
        if (total == 0) return 0;
        var earned = list.Sum(i => i.Status switch
        {
            SeoItemStatus.Pass => i.Weight,
            SeoItemStatus.Warning => i.Weight / 2.0,
            _ => 0
        });
        return (int)Math.Round(earned * 100 / total);
    }

    private static SeoItem EvaluateTitle(string? title)
    {
        if (string.IsNullOrEmpty(title))
            return new("title", "Título (title)", SeoItemStatus.Fail, "La página no tiene título.", 20);
        if (title.Length < 10 || title.Length > 65)
            return new("title", "Título (title)", SeoItemStatus.Warning,
                $"{title.Length} caracteres (ideal 10–65): \"{title}\"", 20);
        return new("title", "Título (title)", SeoItemStatus.Pass, $"\"{title}\"", 20);
    }

    private static SeoItem EvaluateDescription(string? description)
    {
        if (string.IsNullOrEmpty(description))
            return new("description", "Meta description", SeoItemStatus.Fail, "No hay meta description.", 20);
        if (description.Length < 50 || description.Length > 160)
            return new("description", "Meta description", SeoItemStatus.Warning,
                $"{description.Length} caracteres (ideal 50–160).", 20);
        return new("description", "Meta description", SeoItemStatus.Pass, $"{description.Length} caracteres.", 20);
    }

    private static SeoItem EvaluateH1(int count) => count switch
    {
        0 => new("h1", "Encabezado H1", SeoItemStatus.Fail, "No hay ningún H1.", 15),
        1 => new("h1", "Encabezado H1", SeoItemStatus.Pass, "Un único H1.", 15),
        _ => new("h1", "Encabezado H1", SeoItemStatus.Warning, $"Hay {count} H1 (lo ideal es uno).", 15)
    };

    private static SeoItem EvaluateRobots(string? robots)
    {
        if (robots is not null && robots.Contains("noindex", StringComparison.OrdinalIgnoreCase))
            return new("robots", "Indexación (robots)", SeoItemStatus.Fail,
                $"robots=\"{robots}\": Google no indexará la página.", 15);
        return new("robots", "Indexación (robots)", SeoItemStatus.Pass,
            robots is null ? "Indexable (sin restricciones)." : $"robots=\"{robots}\"", 15);
    }

    private static SeoItem EvaluateImages(int total, int withoutAlt)
    {
        if (withoutAlt == 0)
            return new("alt", "Imágenes con texto alternativo", SeoItemStatus.Pass,
                total == 0 ? "No hay imágenes." : $"Las {total} imágenes tienen alt.", 10);
        var ratio = (double)withoutAlt / total;
        return new("alt", "Imágenes con texto alternativo",
            ratio > 0.3 ? SeoItemStatus.Fail : SeoItemStatus.Warning,
            $"{withoutAlt} de {total} imágenes sin atributo alt.", 10);
    }

    private static string? Clean(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        return string.Join(' ', value.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
    }
}
