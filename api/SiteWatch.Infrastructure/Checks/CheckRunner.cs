using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SiteWatch.Core.Common;
using SiteWatch.Core.Entities;
using SiteWatch.Core.Interfaces;
using SiteWatch.Infrastructure.Data;
using SiteWatch.Infrastructure.Services;

namespace SiteWatch.Infrastructure.Checks;

public class CheckRunner(
    AppDbContext db,
    ISiteChecker checker,
    IIncidentService incidents,
    IAlertService alerts,
    TimeProvider clock,
    ILogger<CheckRunner> logger) : ICheckRunner
{
    public async Task<Check> RunAsync(int siteId, CancellationToken ct = default)
    {
        var site = await db.Sites.FirstOrDefaultAsync(s => s.Id == siteId, ct)
                   ?? throw new NotFoundException($"Site {siteId} not found.");

        var result = await checker.CheckAsync(site.Url, ct);
        var now = clock.GetUtcNow().UtcDateTime;

        var check = new Check
        {
            SiteId = site.Id, CheckedAt = now, IsUp = result.IsUp, StatusCode = result.StatusCode,
            ResponseTimeMs = result.ResponseTimeMs, Error = result.Error
        };
        db.Checks.Add(check);

        // Refresh the denormalized snapshot
        site.CurrentStatus = result.IsUp ? SiteStatus.Up : SiteStatus.Down;
        site.LastCheckedAt = now;
        site.NextCheckAt = now.AddMinutes(site.CheckIntervalMinutes);
        site.LastStatusCode = result.StatusCode;
        site.LastResponseMs = result.ResponseTimeMs;
        if (result.SslExpiresAt is { } expires)
        {
            site.SslExpiresAt = expires;
            site.SslDaysRemaining = (int)Math.Floor((expires - now).TotalDays);
        }
        if (result.Seo is not null)
        {
            site.SeoScore = result.Seo.Score;
            site.SeoReportJson = JsonSerializer.Serialize(result.Seo, Mapping.Json);
        }
        if (result.WordPress is not null)
        {
            site.IsWordPress = result.WordPress.IsWordPress;
            site.WordPressVersion = result.WordPress.Version;
        }

        var pending = new List<AlertMessage>();
        var (transition, incident) = await incidents.ProcessAsync(site, result.IsUp, result.Error, now, ct);
        if (transition == IncidentTransition.Opened)
        {
            pending.Add(new AlertMessage(AlertKind.SiteDown, site.Name, site.Url,
                $"🔴 {site.Name} está caído",
                $"{site.Url} no responde correctamente. Motivo: {result.Error ?? "desconocido"}."));
        }
        else if (transition == IncidentTransition.Resolved && incident is not null)
        {
            pending.Add(new AlertMessage(AlertKind.SiteRecovered, site.Name, site.Url,
                $"🟢 {site.Name} volvió a estar en línea",
                $"{site.Url} responde otra vez. Estuvo caído {FormatDuration(incident.DurationSeconds ?? 0)}."));
        }

        // SSL warning at most once a day
        if (site.SslDaysRemaining is { } days && days < StatsService.SslWarningDays
            && (site.LastSslAlertAt is null || now - site.LastSslAlertAt > TimeSpan.FromHours(24)))
        {
            site.LastSslAlertAt = now;
            pending.Add(new AlertMessage(AlertKind.SslExpiring, site.Name, site.Url,
                $"⚠️ El certificado SSL de {site.Name} vence en {days} días",
                $"El certificado de {site.Url} vence el {site.SslExpiresAt:dd/MM/yyyy}. Renovalo para evitar avisos de seguridad en el navegador."));
        }

        await db.SaveChangesAsync(ct);
        logger.LogInformation("Checked {Site}: {Status} {Code} in {Ms} ms", site.Name, site.CurrentStatus, result.StatusCode, result.ResponseTimeMs);

        foreach (var alert in pending)
            await alerts.NotifyAsync(alert, ct);

        return check;
    }

    public static string FormatDuration(int seconds)
    {
        var t = TimeSpan.FromSeconds(seconds);
        if (t.TotalMinutes < 1) return $"{t.Seconds} s";
        if (t.TotalHours < 1) return $"{(int)t.TotalMinutes} min";
        return $"{(int)t.TotalHours} h {t.Minutes} min";
    }
}
