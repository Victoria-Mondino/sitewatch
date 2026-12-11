using Microsoft.EntityFrameworkCore;
using SiteWatch.Core.Common;
using SiteWatch.Core.Dtos;
using SiteWatch.Core.Entities;
using SiteWatch.Core.Interfaces;
using SiteWatch.Infrastructure.Data;

namespace SiteWatch.Infrastructure.Services;

/// <summary>
/// All aggregations run in SQL (GROUP BY) and are served by the (SiteId, CheckedAt) index,
/// so they stay fast even with millions of rows.
/// </summary>
public class StatsService(AppDbContext db, TimeProvider clock) : IStatsService
{
    public const int SslWarningDays = 15;

    /// <summary>Uptime % per site for a window. One query for all sites.</summary>
    public async Task<Dictionary<int, double?>> GetUptimeBySiteAsync(TimeSpan window, CancellationToken ct = default)
    {
        var from = clock.GetUtcNow().UtcDateTime - window;
        var rows = await db.Checks.AsNoTracking()
            .Where(c => c.CheckedAt >= from)
            .GroupBy(c => c.SiteId)
            .Select(g => new { SiteId = g.Key, Total = g.Count(), Up = g.Count(c => c.IsUp) })
            .ToListAsync(ct);
        return rows.ToDictionary(r => r.SiteId, r => Uptime.Percent(r.Up, r.Total));
    }

    public async Task<double?> GetUptimeAsync(int siteId, TimeSpan window, CancellationToken ct = default)
    {
        var from = clock.GetUtcNow().UtcDateTime - window;
        var row = await db.Checks.AsNoTracking()
            .Where(c => c.SiteId == siteId && c.CheckedAt >= from)
            .GroupBy(c => c.SiteId)
            .Select(g => new { Total = g.Count(), Up = g.Count(c => c.IsUp) })
            .FirstOrDefaultAsync(ct);
        return row is null ? null : Uptime.Percent(row.Up, row.Total);
    }

    /// <summary>Hourly average response time of successful checks, per site (sparklines).</summary>
    public async Task<Dictionary<int, IReadOnlyList<int>>> GetSparklinesAsync(int hours, CancellationToken ct = default)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        var from = now.AddHours(-hours);
        var rows = await db.Checks.AsNoTracking()
            .Where(c => c.CheckedAt >= from && c.IsUp)
            .GroupBy(c => new { c.SiteId, c.CheckedAt.Date, c.CheckedAt.Hour })
            .Select(g => new { g.Key.SiteId, g.Key.Date, g.Key.Hour, Avg = g.Average(c => c.ResponseTimeMs) })
            .ToListAsync(ct);

        return rows.GroupBy(r => r.SiteId).ToDictionary(
            g => g.Key,
            g => (IReadOnlyList<int>)g.OrderBy(r => r.Date).ThenBy(r => r.Hour).Select(r => (int)r.Avg).ToList());
    }

    public async Task<IReadOnlyList<ResponseTimePointDto>> GetResponseTimesAsync(int? siteId, int hours, CancellationToken ct = default)
    {
        hours = Math.Clamp(hours, 1, 24 * 30);
        var now = clock.GetUtcNow().UtcDateTime;
        var from = now.AddHours(-hours);
        // 15 min buckets up to 24 h, hourly beyond that (MOD keeps integer math in MySQL)
        var bucketMinutes = hours <= 24 ? 15 : 60;

        var query = db.Checks.AsNoTracking().Where(c => c.CheckedAt >= from && c.IsUp);
        if (siteId is not null) query = query.Where(c => c.SiteId == siteId);

        var rows = await query
            .GroupBy(c => new { c.CheckedAt.Date, c.CheckedAt.Hour, SlotStart = c.CheckedAt.Minute - c.CheckedAt.Minute % bucketMinutes })
            .Select(g => new
            {
                g.Key.Date, g.Key.Hour, g.Key.SlotStart,
                Avg = g.Average(c => c.ResponseTimeMs), Max = g.Max(c => c.ResponseTimeMs), Count = g.Count()
            })
            .ToListAsync(ct);

        return rows
            .Select(r => new ResponseTimePointDto(
                DateTime.SpecifyKind(r.Date.AddHours(r.Hour).AddMinutes(r.SlotStart), DateTimeKind.Utc),
                (int)Math.Round(r.Avg), r.Max, r.Count))
            .OrderBy(p => p.Time)
            .ToList();
    }

    public async Task<IReadOnlyList<DailyUptimeDto>> GetDailyUptimeAsync(IReadOnlyCollection<int>? siteIds, int days, CancellationToken ct = default)
    {
        var bySite = await GetDailyBySiteAsync(siteIds, days, ct);
        var today = DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime);
        var merged = bySite.Values.SelectMany(x => x)
            .GroupBy(x => x.Date)
            .ToDictionary(g => g.Key, g => (Total: g.Sum(x => x.Total), Down: g.Sum(x => x.Down)));
        return FillDays(today, days, merged);
    }

    public async Task<IReadOnlyList<CheckDto>> GetRecentChecksAsync(int siteId, int limit, CancellationToken ct = default) =>
        await db.Checks.AsNoTracking()
            .Where(c => c.SiteId == siteId)
            .OrderByDescending(c => c.CheckedAt)
            .Take(Math.Clamp(limit, 1, 500))
            .Select(c => new CheckDto(c.CheckedAt, c.IsUp, c.StatusCode, c.ResponseTimeMs, c.Error))
            .ToListAsync(ct);

    public async Task<IReadOnlyList<IncidentDto>> GetIncidentsAsync(int? siteId, int limit, CancellationToken ct = default)
    {
        var query = db.Incidents.AsNoTracking().AsQueryable();
        if (siteId is not null) query = query.Where(i => i.SiteId == siteId);
        return await query
            .OrderByDescending(i => i.StartedAt)
            .Take(Math.Clamp(limit, 1, 200))
            .Select(i => new IncidentDto(i.Id, i.SiteId, i.Site!.Name, i.StartedAt, i.EndedAt, i.DurationSeconds, i.Cause))
            .ToListAsync(ct);
    }

    public async Task<DashboardDto> GetDashboardAsync(CancellationToken ct = default)
    {
        var sites = await db.Sites.AsNoTracking().ToListAsync(ct);
        var active = sites.Where(s => s.IsActive).ToList();
        var uptime30 = await GetUptimeBySiteAsync(TimeSpan.FromDays(30), ct);
        var activeUptimes = active.Select(s => uptime30.GetValueOrDefault(s.Id)).Where(u => u is not null).Select(u => u!.Value).ToList();

        var since = clock.GetUtcNow().UtcDateTime.AddHours(-24);
        var avgMs = await db.Checks.AsNoTracking()
            .Where(c => c.CheckedAt >= since && c.IsUp)
            .Select(c => (double?)c.ResponseTimeMs)
            .AverageAsync(ct);

        return new DashboardDto(
            TotalSites: sites.Count,
            ActiveSites: active.Count,
            SitesUp: active.Count(s => s.CurrentStatus == SiteStatus.Up),
            SitesDown: active.Count(s => s.CurrentStatus == SiteStatus.Down),
            AvgUptime30d: activeUptimes.Count == 0 ? null : Math.Round(activeUptimes.Average(), 3),
            AvgResponseMs24h: avgMs is null ? null : (int)Math.Round(avgMs.Value),
            SslExpiringSoon: active.Count(s => s.SslDaysRemaining is not null && s.SslDaysRemaining < SslWarningDays),
            ResponseTimes: await GetResponseTimesAsync(null, 24, ct),
            UptimeDaily: await GetDailyUptimeAsync(active.Select(s => s.Id).ToList(), 90, ct),
            RecentIncidents: await GetIncidentsAsync(null, 8, ct));
    }

    public async Task<PublicStatusPageDto> GetPublicStatusAsync(string clientSlug, CancellationToken ct = default)
    {
        var client = await db.Clients.AsNoTracking()
                         .Include(c => c.Sites.Where(s => s.IsActive))
                         .FirstOrDefaultAsync(c => c.Slug == clientSlug, ct)
                     ?? throw new NotFoundException($"Client '{clientSlug}' not found.");

        var ids = client.Sites.Select(s => s.Id).ToList();
        var daily = await GetDailyBySiteAsync(ids, 90, ct);
        var today = DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime);

        var sites = client.Sites.OrderBy(s => s.Name).Select(s =>
        {
            var days = daily.GetValueOrDefault(s.Id) ?? [];
            var total = days.Sum(d => d.Total);
            var down = days.Sum(d => d.Down);
            return new PublicSiteStatusDto(s.Name, s.Url, Mapping.StatusText(s.CurrentStatus, s.IsActive),
                Uptime.Percent(total - down, total),
                FillDays(today, 90, days.ToDictionary(d => d.Date, d => (d.Total, d.Down))));
        }).ToList();

        var overall = sites.Count == 0 ? "unknown"
            : sites.All(s => s.Status == "up") ? "operational"
            : sites.All(s => s.Status == "down") ? "major_outage"
            : sites.Any(s => s.Status == "down") ? "partial_outage" : "operational";

        var cutoff = clock.GetUtcNow().UtcDateTime.AddDays(-30);
        var incidents = await db.Incidents.AsNoTracking()
            .Where(i => ids.Contains(i.SiteId) && i.StartedAt >= cutoff)
            .OrderByDescending(i => i.StartedAt)
            .Take(20)
            .Select(i => new IncidentDto(i.Id, i.SiteId, i.Site!.Name, i.StartedAt, i.EndedAt, i.DurationSeconds, i.Cause))
            .ToListAsync(ct);

        return new PublicStatusPageDto(client.Name, client.Slug, overall, clock.GetUtcNow().UtcDateTime, sites, incidents);
    }

    public async Task<BadgeDto> GetBadgeAsync(int siteId, CancellationToken ct = default)
    {
        var site = await db.Sites.AsNoTracking().FirstOrDefaultAsync(s => s.Id == siteId, ct)
                   ?? throw new NotFoundException($"Site {siteId} not found.");
        var uptime = await GetUptimeAsync(siteId, TimeSpan.FromDays(30), ct);
        return new BadgeDto(site.Id, site.Name, Mapping.StatusText(site.CurrentStatus, site.IsActive), uptime, site.LastResponseMs);
    }

    private record DayRow(DateOnly Date, int Total, int Down);

    private async Task<Dictionary<int, List<DayRow>>> GetDailyBySiteAsync(IReadOnlyCollection<int>? siteIds, int days, CancellationToken ct)
    {
        days = Math.Clamp(days, 1, 365);
        var from = clock.GetUtcNow().UtcDateTime.Date.AddDays(-(days - 1));
        var query = db.Checks.AsNoTracking().Where(c => c.CheckedAt >= from);
        if (siteIds is not null) query = query.Where(c => siteIds.Contains(c.SiteId));

        var rows = await query
            .GroupBy(c => new { c.SiteId, c.CheckedAt.Date })
            .Select(g => new { g.Key.SiteId, g.Key.Date, Total = g.Count(), Down = g.Count(c => !c.IsUp) })
            .ToListAsync(ct);

        return rows.GroupBy(r => r.SiteId).ToDictionary(
            g => g.Key,
            g => g.Select(r => new DayRow(DateOnly.FromDateTime(r.Date), r.Total, r.Down)).ToList());
    }

    private static List<DailyUptimeDto> FillDays(DateOnly today, int days, Dictionary<DateOnly, (int Total, int Down)> data)
    {
        var result = new List<DailyUptimeDto>(days);
        for (var i = days - 1; i >= 0; i--)
        {
            var d = today.AddDays(-i);
            result.Add(data.TryGetValue(d, out var v)
                ? new DailyUptimeDto(d, Uptime.Percent(v.Total - v.Down, v.Total), v.Total, v.Down)
                : new DailyUptimeDto(d, null, 0, 0));
        }
        return result;
    }
}
