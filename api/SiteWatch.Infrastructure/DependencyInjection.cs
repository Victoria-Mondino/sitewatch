using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SiteWatch.Core.Interfaces;
using SiteWatch.Infrastructure.Alerts;
using SiteWatch.Infrastructure.Checks;
using SiteWatch.Infrastructure.Data;
using SiteWatch.Infrastructure.Reports;
using SiteWatch.Infrastructure.Services;
using SiteWatch.Infrastructure.Workers;

namespace SiteWatch.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration config)
    {
        var cs = config.GetConnectionString("Default")
                 ?? throw new InvalidOperationException("ConnectionStrings:Default is missing.");

        services.AddDbContext<AppDbContext>(o => o.UseMySql(cs, DbConfig.ServerVersion,
            my => my.EnableRetryOnFailure(3)));

        services.AddSingleton(TimeProvider.System);
        services.Configure<JwtOptions>(config.GetSection(JwtOptions.Section));

        services.AddScoped<StatsService>();
        services.AddScoped<IStatsService>(sp => sp.GetRequiredService<StatsService>());
        services.AddScoped<ISiteService, SiteService>();
        services.AddScoped<IIncidentService, IncidentService>();
        services.AddScoped<IAuthService, AuthService>();

        // Checks + background worker
        services.Configure<WorkerOptions>(config.GetSection(WorkerOptions.Section));
        services.AddHttpClient(HttpSiteChecker.ClientName, c =>
            {
                c.Timeout = Timeout.InfiniteTimeSpan; // per-check timeout handled by the checker
                c.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0 (compatible; SiteWatchBot/1.0; +https://github.com/sitewatch)");
                c.DefaultRequestHeaders.Accept.ParseAdd("text/html,application/xhtml+xml;q=0.9,*/*;q=0.8");
            })
            .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
            {
                AutomaticDecompression = System.Net.DecompressionMethods.All,
                AllowAutoRedirect = true,
                MaxAutomaticRedirections = 5,
                PooledConnectionLifetime = TimeSpan.FromMinutes(5)
            });
        services.AddSingleton<ISslInspector, SslInspector>();
        services.AddSingleton<ISiteChecker, HttpSiteChecker>();
        services.AddScoped<ICheckRunner, CheckRunner>();
        services.AddHostedService<CheckWorker>();

        // Alerts
        services.Configure<AlertOptions>(config.GetSection(AlertOptions.Section));
        services.AddHttpClient(nameof(WebhookAlertChannel), c => c.Timeout = TimeSpan.FromSeconds(10));
        services.AddSingleton<IAlertChannel, EmailAlertChannel>();
        services.AddSingleton<IAlertChannel, WebhookAlertChannel>();
        services.AddSingleton<IAlertService, AlertService>();

        // AI reports (Anthropic -> OpenAI -> rules)
        services.Configure<AiOptions>(config.GetSection(AiOptions.Section));
        services.PostConfigure<AiOptions>(o =>
        {
            // Standard provider env vars work too (ANTHROPIC_API_KEY / OPENAI_API_KEY)
            if (string.IsNullOrWhiteSpace(o.AnthropicApiKey)) o.AnthropicApiKey = config["ANTHROPIC_API_KEY"];
            if (string.IsNullOrWhiteSpace(o.OpenAiApiKey)) o.OpenAiApiKey = config["OPENAI_API_KEY"];
        });
        services.AddHttpClient(nameof(OpenAiReportGenerator), c => c.Timeout = TimeSpan.FromSeconds(60));
        services.AddScoped<IReportGenerator, AnthropicReportGenerator>();
        services.AddScoped<IReportGenerator, OpenAiReportGenerator>();
        services.AddScoped<IReportGenerator, RuleBasedReportGenerator>();
        services.AddScoped<IReportService, ReportService>();

        return services;
    }
}
