namespace SiteWatch.Core.Entities;

public enum SiteStatus
{
    Unknown = 0,
    Up = 1,
    Down = 2
}

/// <summary>A monitored website plus a denormalized snapshot of its latest check.</summary>
public class Site
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Url { get; set; } = string.Empty;
    public int ClientId { get; set; }
    public Client? Client { get; set; }

    /// <summary>Allowed values: 1, 5 or 15 minutes.</summary>
    public int CheckIntervalMinutes { get; set; } = 5;

    /// <summary>Comma separated tags (kept simple on purpose).</summary>
    public string Tags { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Latest check snapshot (avoids scanning the history for list views)
    public SiteStatus CurrentStatus { get; set; } = SiteStatus.Unknown;
    public DateTime? LastCheckedAt { get; set; }
    public DateTime? NextCheckAt { get; set; }
    public int? LastStatusCode { get; set; }
    public int? LastResponseMs { get; set; }
    public DateTime? SslExpiresAt { get; set; }
    public int? SslDaysRemaining { get; set; }
    public int? SeoScore { get; set; }
    /// <summary>Serialized <see cref="Seo.SeoReport"/> from the latest successful check.</summary>
    public string? SeoReportJson { get; set; }
    public bool IsWordPress { get; set; }
    public string? WordPressVersion { get; set; }
    public DateTime? LastSslAlertAt { get; set; }

    public List<Check> Checks { get; set; } = new();
    public List<Incident> Incidents { get; set; } = new();

    public IReadOnlyList<string> TagList =>
        Tags.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
}
