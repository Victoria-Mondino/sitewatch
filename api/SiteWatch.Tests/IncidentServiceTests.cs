using SiteWatch.Core.Interfaces;
using SiteWatch.Infrastructure.Services;

namespace SiteWatch.Tests;

public class IncidentServiceTests
{
    [Fact]
    public async Task Opens_incident_when_site_goes_down_and_closes_with_duration()
    {
        await using var db = TestDb.Create();
        var site = TestDb.AddSite(db);
        var svc = new IncidentService(db);
        var start = new DateTime(2026, 1, 1, 10, 0, 0, DateTimeKind.Utc);

        var (opened, incident) = await svc.ProcessAsync(site, false, "HTTP 503", start);
        await db.SaveChangesAsync();
        Assert.Equal(IncidentTransition.Opened, opened);
        Assert.True(incident!.IsOpen);

        // Still down: no duplicate incident
        var (still, _) = await svc.ProcessAsync(site, false, "HTTP 503", start.AddMinutes(5));
        await db.SaveChangesAsync();
        Assert.Equal(IncidentTransition.None, still);
        Assert.Single(db.Incidents);

        var (resolved, closed) = await svc.ProcessAsync(site, true, null, start.AddMinutes(12));
        await db.SaveChangesAsync();
        Assert.Equal(IncidentTransition.Resolved, resolved);
        Assert.Equal(12 * 60, closed!.DurationSeconds);
        Assert.False(closed.IsOpen);
    }

    [Fact]
    public async Task Up_site_without_incident_is_noop()
    {
        await using var db = TestDb.Create();
        var site = TestDb.AddSite(db);
        var (t, i) = await new IncidentService(db).ProcessAsync(site, true, null, DateTime.UtcNow);
        Assert.Equal(IncidentTransition.None, t);
        Assert.Null(i);
    }
}
