using Microsoft.EntityFrameworkCore;
using SiteWatch.Core.Entities;
using SiteWatch.Core.Interfaces;
using SiteWatch.Infrastructure.Data;

namespace SiteWatch.Infrastructure.Services;

public class IncidentService(AppDbContext db) : IIncidentService
{
    public async Task<(IncidentTransition Transition, Incident? Incident)> ProcessAsync(
        Site site, bool isUp, string? cause, DateTime at, CancellationToken ct = default)
    {
        var open = await db.Incidents.FirstOrDefaultAsync(i => i.SiteId == site.Id && i.EndedAt == null, ct);

        if (!isUp && open is null)
        {
            var incident = new Incident { SiteId = site.Id, StartedAt = at, Cause = Truncate(cause ?? "Unknown error", 300) };
            db.Incidents.Add(incident);
            return (IncidentTransition.Opened, incident);
        }

        if (isUp && open is not null)
        {
            open.EndedAt = at;
            open.DurationSeconds = (int)Math.Max(0, (at - open.StartedAt).TotalSeconds);
            return (IncidentTransition.Resolved, open);
        }

        return (IncidentTransition.None, open);
    }

    private static string Truncate(string value, int max) => value.Length <= max ? value : value[..max];
}
