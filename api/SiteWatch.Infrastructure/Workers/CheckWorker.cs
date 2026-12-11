using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SiteWatch.Core.Interfaces;
using SiteWatch.Infrastructure.Checks;
using SiteWatch.Infrastructure.Data;

namespace SiteWatch.Infrastructure.Workers;

/// <summary>
/// Polls for sites whose NextCheckAt is due and checks them with bounded parallelism.
/// Each check runs in its own DI scope (own DbContext).
/// </summary>
public class CheckWorker(IServiceScopeFactory scopes, IOptions<WorkerOptions> options, TimeProvider clock, ILogger<CheckWorker> logger)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var opts = options.Value;
        if (!opts.Enabled)
        {
            logger.LogInformation("Check worker disabled by configuration");
            return;
        }

        logger.LogInformation("Check worker started (poll {Poll}s, parallel {Parallel})", opts.PollSeconds, opts.MaxParallel);
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(opts.PollSeconds));
        do
        {
            try
            {
                await RunDueChecksAsync(opts, stoppingToken);
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogError(ex, "Check cycle failed");
            }
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    private async Task RunDueChecksAsync(WorkerOptions opts, CancellationToken ct)
    {
        List<int> due;
        await using (var scope = scopes.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var now = clock.GetUtcNow().UtcDateTime;
            due = await db.Sites.AsNoTracking()
                .Where(s => s.IsActive && (s.NextCheckAt == null || s.NextCheckAt <= now))
                .OrderBy(s => s.NextCheckAt)
                .Select(s => s.Id)
                .Take(100)
                .ToListAsync(ct);
        }

        if (due.Count == 0) return;

        await Parallel.ForEachAsync(due, new ParallelOptions { MaxDegreeOfParallelism = opts.MaxParallel, CancellationToken = ct },
            async (siteId, token) =>
            {
                try
                {
                    await using var scope = scopes.CreateAsyncScope();
                    await scope.ServiceProvider.GetRequiredService<ICheckRunner>().RunAsync(siteId, token);
                }
                catch (Exception ex) when (!token.IsCancellationRequested)
                {
                    logger.LogError(ex, "Check failed for site {SiteId}", siteId);
                }
            });
    }
}
