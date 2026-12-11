using Microsoft.Extensions.Logging;
using SiteWatch.Core.Interfaces;

namespace SiteWatch.Infrastructure.Alerts;

/// <summary>Fans an alert out to every enabled channel; a failing channel never breaks the check.</summary>
public class AlertService(IEnumerable<IAlertChannel> channels, ILogger<AlertService> logger) : IAlertService
{
    public async Task NotifyAsync(AlertMessage message, CancellationToken ct = default)
    {
        var enabled = channels.Where(c => c.IsEnabled).ToList();
        if (enabled.Count == 0)
        {
            logger.LogInformation("Alert (no channels configured): {Title}", message.Title);
            return;
        }

        await Task.WhenAll(enabled.Select(async channel =>
        {
            try
            {
                await channel.SendAsync(message, ct);
                logger.LogInformation("Alert sent via {Channel}: {Title}", channel.Name, message.Title);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogWarning(ex, "Alert channel {Channel} failed", channel.Name);
            }
        }));
    }
}
