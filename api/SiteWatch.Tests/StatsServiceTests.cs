using SiteWatch.Core.Common;
using SiteWatch.Core.Entities;
using SiteWatch.Infrastructure.Services;

namespace SiteWatch.Tests;

public class StatsServiceTests
{
    private static readonly DateTime Now = new(2026, 6, 15, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task Uptime_windows_only_count_checks_inside_the_window()
    {
        await using var db = TestDb.Create();
        var site = TestDb.AddSite(db);
        // Last 24 h: 9 up, 1 down -> 90 %
        for (var i = 0; i < 10; i++)
            db.Checks.Add(new Check { SiteId = site.Id, CheckedAt = Now.AddHours(-i - 1), IsUp = i != 0, ResponseTimeMs = 100 });
        // 3 days ago: 10 down (only affects 7 d / 30 d)
        for (var i = 0; i < 10; i++)
            db.Checks.Add(new Check { SiteId = site.Id, CheckedAt = Now.AddDays(-3).AddMinutes(i), IsUp = false, ResponseTimeMs = 0 });
        await db.SaveChangesAsync();

        var stats = new StatsService(db, new FixedClock(Now));

        Assert.Equal(90, await stats.GetUptimeAsync(site.Id, TimeSpan.FromHours(24)));
        Assert.Equal(45, await stats.GetUptimeAsync(site.Id, TimeSpan.FromDays(7)));
        Assert.Null(await stats.GetUptimeAsync(999, TimeSpan.FromDays(7)));
    }

    [Fact]
    public async Task Daily_uptime_returns_one_entry_per_day_including_gaps()
    {
        await using var db = TestDb.Create();
        var site = TestDb.AddSite(db);
        db.Checks.Add(new Check { SiteId = site.Id, CheckedAt = Now.AddHours(-1), IsUp = true });
        db.Checks.Add(new Check { SiteId = site.Id, CheckedAt = Now.AddHours(-2), IsUp = false });
        await db.SaveChangesAsync();

        var days = await new StatsService(db, new FixedClock(Now)).GetDailyUptimeAsync([site.Id], 90);

        Assert.Equal(90, days.Count);
        Assert.Equal(DateOnly.FromDateTime(Now), days[^1].Date);
        Assert.Equal(50, days[^1].Uptime);
        Assert.Null(days[0].Uptime);
    }

    [Fact]
    public async Task Public_status_reports_partial_outage()
    {
        await using var db = TestDb.Create();
        TestDb.AddSite(db, "A", "Acme");
        var b = TestDb.AddSite(db, "B", "Acme");
        b.CurrentStatus = SiteStatus.Down;
        await db.SaveChangesAsync();

        var page = await new StatsService(db, new FixedClock(Now)).GetPublicStatusAsync("acme");

        Assert.Equal("partial_outage", page.OverallStatus);
        Assert.Equal(2, page.Sites.Count);
    }

    [Fact]
    public async Task Unknown_client_throws_not_found()
    {
        await using var db = TestDb.Create();
        await Assert.ThrowsAsync<NotFoundException>(() => new StatsService(db, new FixedClock(Now)).GetPublicStatusAsync("nope"));
    }

    [Theory]
    [InlineData(0, 0, null)]
    [InlineData(999, 1000, 99.9)]
    [InlineData(10, 10, 100.0)]
    public void Uptime_percent(int up, int total, double? expected) => Assert.Equal(expected, Uptime.Percent(up, total));
}
