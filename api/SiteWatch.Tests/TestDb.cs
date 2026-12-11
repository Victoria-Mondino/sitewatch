using Microsoft.EntityFrameworkCore;
using SiteWatch.Core.Entities;
using SiteWatch.Infrastructure.Data;

namespace SiteWatch.Tests;

internal static class TestDb
{
    public static AppDbContext Create() =>
        new(new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

    public static Site AddSite(AppDbContext db, string name = "Test", string client = "Acme")
    {
        var c = db.Clients.Local.FirstOrDefault(x => x.Name == client) ?? new Client { Name = client, Slug = client.ToLowerInvariant() };
        var site = new Site { Name = name, Url = "https://example.com", Client = c, CurrentStatus = SiteStatus.Up };
        db.Sites.Add(site);
        db.SaveChanges();
        return site;
    }
}

/// <summary>Deterministic clock for time-window tests.</summary>
internal sealed class FixedClock(DateTime utcNow) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => new(utcNow, TimeSpan.Zero);
}
