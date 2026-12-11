using SiteWatch.Core.Dtos;
using SiteWatch.Core.Entities;

namespace SiteWatch.Core.Interfaces;

public interface ISiteService
{
    Task<IReadOnlyList<SiteSummaryDto>> GetAllAsync(CancellationToken ct = default);
    Task<SiteDetailDto> GetByIdAsync(int id, CancellationToken ct = default);
    Task<SiteDetailDto> CreateAsync(SiteRequest request, CancellationToken ct = default);
    Task<SiteDetailDto> UpdateAsync(int id, SiteRequest request, CancellationToken ct = default);
    Task DeleteAsync(int id, CancellationToken ct = default);
}

/// <summary>Read-side aggregations over the check history.</summary>
public interface IStatsService
{
    Task<IReadOnlyList<ResponseTimePointDto>> GetResponseTimesAsync(int? siteId, int hours, CancellationToken ct = default);
    Task<IReadOnlyList<DailyUptimeDto>> GetDailyUptimeAsync(IReadOnlyCollection<int>? siteIds, int days, CancellationToken ct = default);
    Task<IReadOnlyList<CheckDto>> GetRecentChecksAsync(int siteId, int limit, CancellationToken ct = default);
    Task<IReadOnlyList<IncidentDto>> GetIncidentsAsync(int? siteId, int limit, CancellationToken ct = default);
    Task<DashboardDto> GetDashboardAsync(CancellationToken ct = default);
    Task<PublicStatusPageDto> GetPublicStatusAsync(string clientSlug, CancellationToken ct = default);
    Task<BadgeDto> GetBadgeAsync(int siteId, CancellationToken ct = default);
}

public enum IncidentTransition
{
    None,
    Opened,
    Resolved
}

public interface IIncidentService
{
    /// <summary>Opens or closes incidents based on the latest result. Caller saves changes.</summary>
    Task<(IncidentTransition Transition, Incident? Incident)> ProcessAsync(Site site, bool isUp, string? cause, DateTime at, CancellationToken ct = default);
}

public interface IAuthService
{
    Task<LoginResponse?> LoginAsync(LoginRequest request, CancellationToken ct = default);
}

/// <summary>Everything a report generator needs about one site.</summary>
public record ReportContext(SiteDetailDto Site, IReadOnlyList<IncidentDto> Incidents30d);

public interface IReportGenerator
{
    /// <summary>Provider id stored with the report: "anthropic", "openai" or "rules".</summary>
    string Provider { get; }
    bool IsConfigured { get; }
    Task<string> GenerateAsync(ReportContext context, CancellationToken ct = default);
}

public interface IReportService
{
    Task<ReportDto> GenerateAsync(int siteId, CancellationToken ct = default);
    Task<IReadOnlyList<ReportDto>> GetHistoryAsync(int siteId, CancellationToken ct = default);
}
