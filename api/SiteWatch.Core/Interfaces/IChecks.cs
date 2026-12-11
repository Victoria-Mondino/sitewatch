using SiteWatch.Core.Entities;
using SiteWatch.Core.Seo;

namespace SiteWatch.Core.Interfaces;

/// <summary>Raw result of probing a URL once.</summary>
public record CheckResult(
    bool IsUp,
    int? StatusCode,
    int ResponseTimeMs,
    string? Error,
    DateTime? SslExpiresAt,
    SeoReport? Seo,
    WordPressInfo? WordPress);

public interface ISiteChecker
{
    Task<CheckResult> CheckAsync(string url, CancellationToken ct = default);
}

public interface ISslInspector
{
    /// <summary>Returns the leaf certificate expiry, or null for http/unreachable hosts.</summary>
    Task<DateTime?> GetExpiryAsync(Uri uri, CancellationToken ct = default);
}

/// <summary>Runs a full check for one site: probe, persist, incidents, alerts.</summary>
public interface ICheckRunner
{
    Task<Check> RunAsync(int siteId, CancellationToken ct = default);
}

public enum AlertKind
{
    SiteDown,
    SiteRecovered,
    SslExpiring
}

public record AlertMessage(AlertKind Kind, string SiteName, string Url, string Title, string Body);

public interface IAlertChannel
{
    string Name { get; }
    bool IsEnabled { get; }
    Task SendAsync(AlertMessage message, CancellationToken ct = default);
}

public interface IAlertService
{
    /// <summary>Fans out to every enabled channel. Never throws.</summary>
    Task NotifyAsync(AlertMessage message, CancellationToken ct = default);
}
