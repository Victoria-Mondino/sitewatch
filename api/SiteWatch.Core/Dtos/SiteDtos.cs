using System.ComponentModel.DataAnnotations;
using SiteWatch.Core.Seo;

namespace SiteWatch.Core.Dtos;

/// <summary>Create/update payload for a site.</summary>
public class SiteRequest : IValidatableObject
{
    public static readonly int[] AllowedIntervals = [1, 5, 15];

    [Required, StringLength(100, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;

    [Required, StringLength(500)]
    public string Url { get; set; } = string.Empty;

    [Required, StringLength(100, MinimumLength = 2)]
    public string ClientName { get; set; } = string.Empty;

    public int CheckIntervalMinutes { get; set; } = 5;

    public List<string> Tags { get; set; } = new();

    public bool IsActive { get; set; } = true;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (!Uri.TryCreate(Url, UriKind.Absolute, out var uri) || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
            yield return new ValidationResult("Url must be an absolute http(s) URL.", [nameof(Url)]);

        if (!AllowedIntervals.Contains(CheckIntervalMinutes))
            yield return new ValidationResult("CheckIntervalMinutes must be 1, 5 or 15.", [nameof(CheckIntervalMinutes)]);

        if (Tags.Count > 10 || Tags.Any(t => string.IsNullOrWhiteSpace(t) || t.Length > 30 || t.Contains(',')))
            yield return new ValidationResult("Up to 10 tags, 1-30 chars each, no commas.", [nameof(Tags)]);
    }
}

public record SiteSummaryDto(
    int Id,
    string Name,
    string Url,
    string ClientName,
    string ClientSlug,
    int CheckIntervalMinutes,
    IReadOnlyList<string> Tags,
    bool IsActive,
    string Status,
    int? LastStatusCode,
    int? LastResponseMs,
    DateTime? LastCheckedAt,
    double? Uptime24h,
    double? Uptime30d,
    int? SslDaysRemaining,
    int? SeoScore,
    bool IsWordPress,
    IReadOnlyList<int> Sparkline);

public record SiteDetailDto(
    SiteSummaryDto Summary,
    double? Uptime7d,
    int? AvgResponseMs24h,
    DateTime? SslExpiresAt,
    string? WordPressVersion,
    SeoReport? Seo,
    IncidentDto? OpenIncident,
    DateTime CreatedAt);

public record CheckDto(DateTime CheckedAt, bool IsUp, int? StatusCode, int ResponseTimeMs, string? Error);

public record ResponseTimePointDto(DateTime Time, int AvgMs, int MaxMs, int Checks);

public record DailyUptimeDto(DateOnly Date, double? Uptime, int Checks, int DownChecks);

public record IncidentDto(int Id, int SiteId, string SiteName, DateTime StartedAt, DateTime? EndedAt, int? DurationSeconds, string Cause);
