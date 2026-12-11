using SiteWatch.Core.Seo;

namespace SiteWatch.Tests;

public class SeoAnalyzerTests
{
    private const string GoodHtml = """
        <!doctype html><html lang="es"><head>
        <title>Agencia Norte · Diseño web en Córdoba</title>
        <meta name="description" content="Diseñamos sitios rápidos, accesibles y optimizados para buscadores para pymes de todo el país.">
        <meta name="viewport" content="width=device-width, initial-scale=1">
        <link rel="canonical" href="https://agencianorte.com/">
        </head><body><h1>Hola</h1><img src="a.png" alt="Logo"><img src="b.png" alt=""></body></html>
        """;

    [Fact]
    public void Perfect_page_scores_100()
    {
        var report = SeoAnalyzer.Analyze(GoodHtml);

        Assert.Equal(100, report.Score);
        Assert.All(report.Items, i => Assert.Equal(SeoItemStatus.Pass, i.Status));
        Assert.Equal(1, report.H1Count);
        Assert.Equal(0, report.ImagesWithoutAlt);
        Assert.Equal("https://agencianorte.com/", report.Canonical);
    }

    [Fact]
    public void Empty_page_fails_critical_items()
    {
        var report = SeoAnalyzer.Analyze("<html><body></body></html>");

        Assert.True(report.Score < 40, $"score was {report.Score}");
        Assert.Equal(SeoItemStatus.Fail, report.Items.Single(i => i.Key == "title").Status);
        Assert.Equal(SeoItemStatus.Fail, report.Items.Single(i => i.Key == "description").Status);
        Assert.Equal(SeoItemStatus.Fail, report.Items.Single(i => i.Key == "h1").Status);
    }

    [Fact]
    public void Noindex_is_flagged()
    {
        var report = SeoAnalyzer.Analyze(GoodHtml.Replace("</head>", "<meta name=\"robots\" content=\"noindex, nofollow\"></head>"));
        Assert.Equal(SeoItemStatus.Fail, report.Items.Single(i => i.Key == "robots").Status);
    }

    [Fact]
    public void Counts_images_missing_alt_and_multiple_h1()
    {
        var html = GoodHtml.Replace("<h1>Hola</h1>", "<h1>A</h1><h1>B</h1><img src='x.png'><img src='y.png'>");
        var report = SeoAnalyzer.Analyze(html);

        Assert.Equal(2, report.H1Count);
        Assert.Equal(4, report.TotalImages);
        Assert.Equal(2, report.ImagesWithoutAlt);
        Assert.Equal(SeoItemStatus.Warning, report.Items.Single(i => i.Key == "h1").Status);
        Assert.Equal(SeoItemStatus.Fail, report.Items.Single(i => i.Key == "alt").Status);
    }

    [Fact]
    public void Score_weights_warnings_as_half()
    {
        var items = new[]
        {
            new SeoItem("a", "A", SeoItemStatus.Pass, "", 50),
            new SeoItem("b", "B", SeoItemStatus.Warning, "", 50)
        };
        Assert.Equal(75, SeoAnalyzer.CalculateScore(items));
    }
}
