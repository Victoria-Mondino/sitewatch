using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SiteWatch.Core.Common;
using SiteWatch.Core.Entities;

namespace SiteWatch.Infrastructure.Data;

/// <summary>
/// Seeds the admin user and six real public sites with 90 days of synthetic history,
/// so the dashboard looks alive from the first run. The worker then adds real checks.
/// </summary>
public static class DbSeeder
{
    private record SeedSite(string Name, string Url, string Client, int Interval, string Tags,
        int BaseMs, int JitterMs, (int DaysAgo, int Hour, int Minutes)[] Outages);

    private static readonly SeedSite[] Seeds =
    [
        new("Wikipedia", "https://www.wikipedia.org", "Nexo Digital", 5, "ong,contenido", 180, 60, [(41, 3, 25)]),
        new("MDN Web Docs", "https://developer.mozilla.org", "Nexo Digital", 15, "docs,contenido", 260, 90, [(63, 14, 12), (9, 2, 6)]),
        new("GitHub", "https://github.com", "Estudio Pampa", 1, "saas,crítico", 140, 50, [(22, 16, 38)]),
        new("Python.org", "https://www.python.org", "Estudio Pampa", 5, "comunidad", 320, 120, [(75, 9, 55), (34, 21, 18), (4, 11, 9)]),
        new("WordPress.org", "https://wordpress.org", "Kiosco Media", 5, "wordpress,cms", 410, 140, [(52, 6, 30), (15, 19, 14)]),
        new("TechCrunch", "https://techcrunch.com", "Kiosco Media", 15, "wordpress,medios", 520, 180, [(68, 12, 47), (28, 1, 22), (2, 17, 11)])
    ];

    public static async Task SeedAsync(AppDbContext db, string adminUser, string adminPassword, ILogger logger, CancellationToken ct = default)
    {
        if (!await db.Users.AnyAsync(u => u.Username == adminUser, ct))
        {
            db.Users.Add(new User { Username = adminUser, PasswordHash = BCrypt.Net.BCrypt.HashPassword(adminPassword) });
            await db.SaveChangesAsync(ct);
            logger.LogInformation("Seeded admin user '{User}'", adminUser);
        }

        if (await db.Sites.AnyAsync(ct)) return;

        logger.LogInformation("Seeding demo sites with 90 days of synthetic history...");
        var rng = new Random(42);
        var now = DateTime.UtcNow;
        var clients = new Dictionary<string, Client>();

        foreach (var seed in Seeds)
        {
            if (!clients.TryGetValue(seed.Client, out var client))
            {
                client = new Client { Name = seed.Client, Slug = Slug.From(seed.Client), CreatedAt = now.AddDays(-120) };
                clients[seed.Client] = client;
                db.Clients.Add(client);
            }

            var site = new Site
            {
                Name = seed.Name, Url = seed.Url, Client = client, CheckIntervalMinutes = seed.Interval,
                Tags = seed.Tags, CreatedAt = now.AddDays(-91)
            };

            var windows = seed.Outages
                .Select(o => (Start: now.Date.AddDays(-o.DaysAgo).AddHours(o.Hour), Minutes: o.Minutes))
                .ToList();

            foreach (var w in windows)
            {
                site.Incidents.Add(new Incident
                {
                    StartedAt = w.Start, EndedAt = w.Start.AddMinutes(w.Minutes), DurationSeconds = w.Minutes * 60,
                    Cause = rng.Next(3) switch { 0 => "HTTP 503 Service Unavailable", 1 => "Timeout después de 15 s", _ => "HTTP 502 Bad Gateway" }
                });
            }

            // 30 min resolution for old history, 5 min for the last 48 h (smooth 24 h charts)
            var t = now.AddDays(-90);
            while (t < now)
            {
                var step = t < now.AddHours(-48) ? 30 : 5;
                var down = windows.Any(w => t >= w.Start && t < w.Start.AddMinutes(w.Minutes));
                var wave = Math.Sin((t.Hour + t.Minute / 60.0) / 24 * Math.PI * 2) * seed.JitterMs * 0.4;
                var spike = rng.NextDouble() < 0.01 ? rng.Next(400, 1400) : 0;
                var ms = (int)Math.Max(40, seed.BaseMs + wave + rng.Next(-seed.JitterMs / 2, seed.JitterMs) + spike);

                site.Checks.Add(new Check
                {
                    CheckedAt = t, IsUp = !down, StatusCode = down ? 503 : 200,
                    ResponseTimeMs = down ? 15000 : ms, Error = down ? "Service Unavailable" : null
                });
                t = t.AddMinutes(step);
            }

            var last = site.Checks[^1];
            site.CurrentStatus = last.IsUp ? SiteStatus.Up : SiteStatus.Down;
            site.LastCheckedAt = last.CheckedAt;
            site.LastStatusCode = last.StatusCode;
            site.LastResponseMs = last.ResponseTimeMs;

            // Attach the full graph once it is built
            db.Sites.Add(site);
        }

        await db.SaveChangesAsync(ct);
        db.ChangeTracker.Clear();
        logger.LogInformation("Seed complete: {Sites} sites", Seeds.Length);
    }
}
