using Microsoft.Extensions.Logging.Abstractions;
using SiteWatch.Core.Dtos;
using SiteWatch.Core.Entities;
using SiteWatch.Core.Interfaces;
using SiteWatch.Core.Seo;
using SiteWatch.Infrastructure.Reports;
using SiteWatch.Infrastructure.Services;

namespace SiteWatch.Tests;

public class ReportTests
{
    private static ReportContext Context(string status = "up", int? ssl = 80, int ms = 250, string? wpVersion = null)
    {
        var seo = SeoAnalyzer.Analyze("<html lang='es'><head><title>Tienda de ejemplo online</title><meta name='viewport' content='width=device-width'></head><body><h1>Hola</h1></body></html>");
        var summary = new SiteSummaryDto(1, "Tienda", "https://tienda.com", "Acme", "acme", 5, [], true, status, 200, ms, DateTime.UtcNow,
            99.99, 99.95, ssl, seo.Score, wpVersion is not null, []);
        var open = status == "down" ? new IncidentDto(1, 1, "Tienda", DateTime.UtcNow, null, null, "HTTP 500") : null;
        return new ReportContext(new SiteDetailDto(summary, 99.9, ms, null, wpVersion, seo, open, DateTime.UtcNow), []);
    }

    [Fact]
    public void Rule_report_has_all_sections_in_spanish()
    {
        var text = RuleBasedReportGenerator.Build(Context());
        Assert.Contains("## Resumen", text);
        Assert.Contains("## Lo que está bien", text);
        Assert.Contains("## Problemas detectados", text);
        Assert.Contains("## Recomendaciones", text);
        Assert.Contains("meta description", text); // missing description -> advice
    }

    [Fact]
    public void Rule_report_flags_urgent_issues()
    {
        var text = RuleBasedReportGenerator.Build(Context(status: "down", ssl: 6, ms: 1200, wpVersion: "6.4.2"));
        Assert.Contains("🔴", text);
        Assert.Contains("vence en 6 días", text);
        Assert.Contains("1200 ms", text);
        Assert.Contains("6.4.2", text);
    }

    private sealed class FailingGenerator : IReportGenerator
    {
        public string Provider => "anthropic";
        public bool IsConfigured => true;
        public Task<string> GenerateAsync(ReportContext context, CancellationToken ct = default) => throw new HttpRequestException("boom");
    }

    [Fact]
    public async Task Falls_back_to_rules_when_llm_fails()
    {
        await using var db = TestDb.Create();
        var site = TestDb.AddSite(db);
        var clock = new FixedClock(DateTime.UtcNow);
        var stats = new StatsService(db, clock);
        var service = new ReportService(db, new SiteService(db, stats), stats,
            [new FailingGenerator(), new RuleBasedReportGenerator()], clock, NullLogger<ReportService>.Instance);

        var report = await service.GenerateAsync(site.Id);

        Assert.Equal("rules", report.Provider);
        Assert.Contains("## Resumen", report.Content);
        Assert.Single(db.Reports);
    }
}

public class ReportFormattingTests
{
    [Fact]
    public void Uses_decimal_comma_without_culture_data()
    {
        var text = RuleBasedReportGenerator.Build(new ReportContext(
            new SiteDetailDto(new SiteSummaryDto(1, "A", "https://a.com", "C", "c", 5, [], true, "up", 200, 100, null, 99.5, 98.75, 60, null, false, []),
                null, 100, null, null, null, null, DateTime.UtcNow), []));
        Assert.Contains("98,75%", text);
    }
}
