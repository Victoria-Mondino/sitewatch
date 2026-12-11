using Microsoft.Extensions.Logging.Abstractions;
using SiteWatch.Core.Entities;
using SiteWatch.Core.Interfaces;
using SiteWatch.Core.Seo;
using SiteWatch.Infrastructure.Alerts;
using SiteWatch.Infrastructure.Checks;
using SiteWatch.Infrastructure.Services;

namespace SiteWatch.Tests;

public class CheckRunnerTests
{
    private static readonly DateTime Now = new(2026, 3, 1, 12, 0, 0, DateTimeKind.Utc);

    private sealed class FakeChecker(params CheckResult[] results) : ISiteChecker
    {
        private int _i;
        public Task<CheckResult> CheckAsync(string url, CancellationToken ct = default) => Task.FromResult(results[Math.Min(_i++, results.Length - 1)]);
    }

    private sealed class RecordingAlerts : IAlertService
    {
        public List<AlertMessage> Sent { get; } = new();
        public Task NotifyAsync(AlertMessage message, CancellationToken ct = default) { Sent.Add(message); return Task.CompletedTask; }
    }

    private static CheckResult Up(DateTime? ssl = null) =>
        new(true, 200, 120, null, ssl ?? Now.AddDays(90), SeoAnalyzer.Analyze("<html><title>Hello world page</title></html>"), new WordPressInfo(true, "6.5"));

    private static readonly CheckResult Down = new(false, 503, 300, "HTTP 503 Service Unavailable", null, null, null);

    [Fact]
    public async Task Down_then_up_opens_and_resolves_incident_with_alerts()
    {
        await using var db = TestDb.Create();
        var site = TestDb.AddSite(db);
        var alerts = new RecordingAlerts();
        var runner = new CheckRunner(db, new FakeChecker(Down, Down, Up()), new IncidentService(db), alerts, new FixedClock(Now), NullLogger<CheckRunner>.Instance);

        await runner.RunAsync(site.Id);
        await runner.RunAsync(site.Id);
        Assert.Equal(SiteStatus.Down, site.CurrentStatus);
        Assert.Single(db.Incidents);
        Assert.Single(alerts.Sent);
        Assert.Equal(AlertKind.SiteDown, alerts.Sent[0].Kind);

        await runner.RunAsync(site.Id);
        Assert.Equal(SiteStatus.Up, site.CurrentStatus);
        Assert.False(db.Incidents.Single().IsOpen);
        Assert.Equal(AlertKind.SiteRecovered, alerts.Sent[^1].Kind);
        Assert.Equal(3, db.Checks.Count());
        Assert.True(site.IsWordPress);
        Assert.Equal("6.5", site.WordPressVersion);
        Assert.NotNull(site.SeoScore);
        Assert.Equal(Now.AddMinutes(site.CheckIntervalMinutes), site.NextCheckAt);
    }

    [Fact]
    public async Task Ssl_expiring_soon_alerts_once_per_day()
    {
        await using var db = TestDb.Create();
        var site = TestDb.AddSite(db);
        var alerts = new RecordingAlerts();
        var runner = new CheckRunner(db, new FakeChecker(Up(Now.AddDays(10))), new IncidentService(db), alerts, new FixedClock(Now), NullLogger<CheckRunner>.Instance);

        await runner.RunAsync(site.Id);
        await runner.RunAsync(site.Id);

        Assert.Equal(10, site.SslDaysRemaining);
        Assert.Single(alerts.Sent, a => a.Kind == AlertKind.SslExpiring);
    }

    [Fact]
    public void Webhook_payload_works_for_slack_and_discord()
    {
        var payload = WebhookAlertChannel.BuildPayload(new AlertMessage(AlertKind.SiteDown, "Shop", "https://shop.com", "Shop caído", "No responde"));
        var json = System.Text.Json.JsonSerializer.Serialize(payload);
        Assert.Contains("\"text\":", json);
        Assert.Contains("\"content\":", json);
    }

    [Theory]
    [InlineData(45, "45 s")]
    [InlineData(720, "12 min")]
    [InlineData(5400, "1 h 30 min")]
    public void Formats_durations(int seconds, string expected) => Assert.Equal(expected, CheckRunner.FormatDuration(seconds));
}
