namespace SiteWatch.Infrastructure.Alerts;

public class AlertOptions
{
    public const string Section = "Alerts";
    public SmtpOptions Smtp { get; set; } = new();
    /// <summary>Slack or Discord incoming webhook URL.</summary>
    public string? WebhookUrl { get; set; }
}

public class SmtpOptions
{
    public string? Host { get; set; }
    public int Port { get; set; } = 587;
    public string? Username { get; set; }
    public string? Password { get; set; }
    public bool UseStartTls { get; set; } = true;
    public string From { get; set; } = "sitewatch@localhost";
    /// <summary>Comma separated recipients.</summary>
    public string? To { get; set; }
}
