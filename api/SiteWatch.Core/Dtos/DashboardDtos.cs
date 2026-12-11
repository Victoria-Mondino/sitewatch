namespace SiteWatch.Core.Dtos;

public record DashboardDto(
    int TotalSites,
    int ActiveSites,
    int SitesUp,
    int SitesDown,
    double? AvgUptime30d,
    int? AvgResponseMs24h,
    int SslExpiringSoon,
    IReadOnlyList<ResponseTimePointDto> ResponseTimes,
    IReadOnlyList<DailyUptimeDto> UptimeDaily,
    IReadOnlyList<IncidentDto> RecentIncidents);

public record PublicSiteStatusDto(
    string Name,
    string Url,
    string Status,
    double? Uptime90d,
    IReadOnlyList<DailyUptimeDto> UptimeDaily);

public record PublicStatusPageDto(
    string ClientName,
    string ClientSlug,
    string OverallStatus,
    DateTime GeneratedAt,
    IReadOnlyList<PublicSiteStatusDto> Sites,
    IReadOnlyList<IncidentDto> Incidents);

public record BadgeDto(int SiteId, string Name, string Status, double? Uptime30d, int? LastResponseMs);

public record ReportDto(int Id, int SiteId, DateTime CreatedAt, string Provider, string Content);

public record LoginRequest(string Username, string Password);

public record LoginResponse(string Token, DateTime ExpiresAt, string Username);
