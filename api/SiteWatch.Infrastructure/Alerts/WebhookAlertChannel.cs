using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;
using SiteWatch.Core.Interfaces;

namespace SiteWatch.Infrastructure.Alerts;

/// <summary>Posts to Slack ("text") and Discord ("content") compatible webhooks with a single payload.</summary>
public class WebhookAlertChannel(IHttpClientFactory factory, IOptions<AlertOptions> options) : IAlertChannel
{
    public string Name => "webhook";
    public bool IsEnabled => Uri.TryCreate(options.Value.WebhookUrl, UriKind.Absolute, out _);

    public static object BuildPayload(AlertMessage m)
    {
        var text = $"*{m.Title}*\n{m.Body}\n{m.Url}";
        return new { text, content = text.Replace("*", "**"), username = "SiteWatch" };
    }

    public async Task SendAsync(AlertMessage message, CancellationToken ct = default)
    {
        var client = factory.CreateClient(nameof(WebhookAlertChannel));
        // Buffered body with Content-Length: some webhook receivers reject chunked requests
        using var content = new StringContent(JsonSerializer.Serialize(BuildPayload(message)), Encoding.UTF8, "application/json");
        using var response = await client.PostAsync(options.Value.WebhookUrl, content, ct);
        response.EnsureSuccessStatusCode();
    }
}
