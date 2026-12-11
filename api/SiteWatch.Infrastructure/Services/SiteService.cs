using Microsoft.EntityFrameworkCore;
using SiteWatch.Core.Common;
using SiteWatch.Core.Dtos;
using SiteWatch.Core.Entities;
using SiteWatch.Core.Interfaces;
using SiteWatch.Infrastructure.Data;

namespace SiteWatch.Infrastructure.Services;

public class SiteService(AppDbContext db, StatsService stats) : ISiteService
{
    public async Task<IReadOnlyList<SiteSummaryDto>> GetAllAsync(CancellationToken ct = default)
    {
        var sites = await db.Sites.AsNoTracking().Include(s => s.Client).OrderBy(s => s.Name).ToListAsync(ct);
        var up24 = await stats.GetUptimeBySiteAsync(TimeSpan.FromHours(24), ct);
        var up30 = await stats.GetUptimeBySiteAsync(TimeSpan.FromDays(30), ct);
        var sparks = await stats.GetSparklinesAsync(24, ct);

        return sites.Select(s => Mapping.ToSummary(s,
            up24.GetValueOrDefault(s.Id), up30.GetValueOrDefault(s.Id), sparks.GetValueOrDefault(s.Id))).ToList();
    }

    public async Task<SiteDetailDto> GetByIdAsync(int id, CancellationToken ct = default)
    {
        var site = await db.Sites.AsNoTracking().Include(s => s.Client).FirstOrDefaultAsync(s => s.Id == id, ct)
                   ?? throw new NotFoundException($"Site {id} not found.");

        var up24 = await stats.GetUptimeAsync(id, TimeSpan.FromHours(24), ct);
        var up7 = await stats.GetUptimeAsync(id, TimeSpan.FromDays(7), ct);
        var up30 = await stats.GetUptimeAsync(id, TimeSpan.FromDays(30), ct);
        var sparks = await stats.GetSparklinesAsync(24, ct);
        var since = DateTime.UtcNow.AddHours(-24);
        var avg = await db.Checks.AsNoTracking()
            .Where(c => c.SiteId == id && c.CheckedAt >= since && c.IsUp)
            .Select(c => (double?)c.ResponseTimeMs).AverageAsync(ct);
        var open = await db.Incidents.AsNoTracking().FirstOrDefaultAsync(i => i.SiteId == id && i.EndedAt == null, ct);

        return new SiteDetailDto(
            Mapping.ToSummary(site, up24, up30, sparks.GetValueOrDefault(id)),
            up7,
            avg is null ? null : (int)Math.Round(avg.Value),
            site.SslExpiresAt,
            site.WordPressVersion,
            Mapping.ParseSeo(site.SeoReportJson),
            open is null ? null : Mapping.ToDto(open, site.Name),
            site.CreatedAt);
    }

    public async Task<SiteDetailDto> CreateAsync(SiteRequest request, CancellationToken ct = default)
    {
        var site = new Site();
        await ApplyAsync(site, request, ct);
        db.Sites.Add(site);
        await db.SaveChangesAsync(ct);
        return await GetByIdAsync(site.Id, ct);
    }

    public async Task<SiteDetailDto> UpdateAsync(int id, SiteRequest request, CancellationToken ct = default)
    {
        var site = await db.Sites.FirstOrDefaultAsync(s => s.Id == id, ct)
                   ?? throw new NotFoundException($"Site {id} not found.");
        var urlChanged = !string.Equals(site.Url, request.Url.Trim(), StringComparison.OrdinalIgnoreCase);
        await ApplyAsync(site, request, ct);
        if (urlChanged)
        {
            // New target: reset the snapshot and check right away
            site.CurrentStatus = SiteStatus.Unknown;
            site.SeoReportJson = null;
            site.SeoScore = null;
            site.SslDaysRemaining = null;
            site.SslExpiresAt = null;
        }
        site.NextCheckAt = null;
        await db.SaveChangesAsync(ct);
        return await GetByIdAsync(id, ct);
    }

    public async Task DeleteAsync(int id, CancellationToken ct = default)
    {
        var site = await db.Sites.FirstOrDefaultAsync(s => s.Id == id, ct)
                   ?? throw new NotFoundException($"Site {id} not found.");
        db.Sites.Remove(site);
        await db.SaveChangesAsync(ct);
    }

    private async Task ApplyAsync(Site site, SiteRequest r, CancellationToken ct)
    {
        var clientName = r.ClientName.Trim();
        var slug = Slug.From(clientName);
        var client = await db.Clients.FirstOrDefaultAsync(c => c.Slug == slug, ct);
        if (client is null)
        {
            client = new Client { Name = clientName, Slug = slug };
            db.Clients.Add(client);
        }

        site.Name = r.Name.Trim();
        site.Url = r.Url.Trim();
        site.Client = client;
        site.CheckIntervalMinutes = r.CheckIntervalMinutes;
        site.Tags = string.Join(',', r.Tags.Select(t => t.Trim().ToLowerInvariant()).Distinct());
        site.IsActive = r.IsActive;
    }
}
