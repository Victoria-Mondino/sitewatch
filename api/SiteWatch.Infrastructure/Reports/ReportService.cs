using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SiteWatch.Core.Dtos;
using SiteWatch.Core.Entities;
using SiteWatch.Core.Interfaces;
using SiteWatch.Infrastructure.Data;

namespace SiteWatch.Infrastructure.Reports;

/// <summary>
/// Tries configured LLM providers in order (Anthropic, then OpenAI) and falls back to the
/// rule-based generator, so "Generar informe" never fails.
/// </summary>
public class ReportService(
    AppDbContext db,
    ISiteService sites,
    IStatsService stats,
    IEnumerable<IReportGenerator> generators,
    TimeProvider clock,
    ILogger<ReportService> logger) : IReportService
{
    private static readonly string[] Order = ["anthropic", "openai", "rules"];

    public async Task<ReportDto> GenerateAsync(int siteId, CancellationToken ct = default)
    {
        var detail = await sites.GetByIdAsync(siteId, ct); // throws NotFound
        var cutoff = clock.GetUtcNow().UtcDateTime.AddDays(-30);
        var incidents = (await stats.GetIncidentsAsync(siteId, 200, ct)).Where(i => i.StartedAt >= cutoff).ToList();
        var context = new ReportContext(detail, incidents);

        var (provider, content) = await RunAsync(context, ct);

        var report = new Report { SiteId = siteId, Provider = provider, Content = content, CreatedAt = clock.GetUtcNow().UtcDateTime };
        db.Reports.Add(report);
        await db.SaveChangesAsync(ct);
        return new ReportDto(report.Id, report.SiteId, report.CreatedAt, report.Provider, report.Content);
    }

    public async Task<IReadOnlyList<ReportDto>> GetHistoryAsync(int siteId, CancellationToken ct = default) =>
        await db.Reports.AsNoTracking()
            .Where(r => r.SiteId == siteId)
            .OrderByDescending(r => r.CreatedAt)
            .Take(20)
            .Select(r => new ReportDto(r.Id, r.SiteId, r.CreatedAt, r.Provider, r.Content))
            .ToListAsync(ct);

    private async Task<(string Provider, string Content)> RunAsync(ReportContext context, CancellationToken ct)
    {
        var ordered = generators.Where(g => g.IsConfigured).OrderBy(g => Array.IndexOf(Order, g.Provider)).ToList();
        foreach (var generator in ordered)
        {
            try
            {
                return (generator.Provider, await generator.GenerateAsync(context, ct));
            }
            catch (Exception ex) when (ex is not OperationCanceledException || !ct.IsCancellationRequested)
            {
                logger.LogWarning(ex, "Report provider {Provider} failed, trying next", generator.Provider);
            }
        }
        // Unreachable in practice: the rule-based generator is always registered and configured
        return ("rules", RuleBasedReportGenerator.Build(context));
    }
}
