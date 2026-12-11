using System.Text.Json;
using SiteWatch.Core.Dtos;
using SiteWatch.Core.Entities;
using SiteWatch.Core.Seo;

namespace SiteWatch.Infrastructure.Services;

internal static class Mapping
{
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public static string StatusText(SiteStatus status, bool isActive) =>
        !isActive ? "paused" : status switch { SiteStatus.Up => "up", SiteStatus.Down => "down", _ => "unknown" };

    public static SiteSummaryDto ToSummary(Site s, double? uptime24h, double? uptime30d, IReadOnlyList<int>? sparkline) => new(
        s.Id, s.Name, s.Url, s.Client?.Name ?? string.Empty, s.Client?.Slug ?? string.Empty,
        s.CheckIntervalMinutes, s.TagList, s.IsActive, StatusText(s.CurrentStatus, s.IsActive),
        s.LastStatusCode, s.LastResponseMs, s.LastCheckedAt, uptime24h, uptime30d,
        s.SslDaysRemaining, s.SeoScore, s.IsWordPress, sparkline ?? []);

    public static IncidentDto ToDto(Incident i, string siteName) =>
        new(i.Id, i.SiteId, siteName, i.StartedAt, i.EndedAt, i.DurationSeconds, i.Cause);

    public static SeoReport? ParseSeo(string? json)
    {
        if (string.IsNullOrEmpty(json)) return null;
        try { return JsonSerializer.Deserialize<SeoReport>(json, Json); }
        catch (JsonException) { return null; }
    }
}
