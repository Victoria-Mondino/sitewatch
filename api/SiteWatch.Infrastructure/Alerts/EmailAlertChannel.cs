using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;
using SiteWatch.Core.Interfaces;

namespace SiteWatch.Infrastructure.Alerts;

public class EmailAlertChannel(IOptions<AlertOptions> options) : IAlertChannel
{
    private SmtpOptions Smtp => options.Value.Smtp;

    public string Name => "email";
    public bool IsEnabled => !string.IsNullOrWhiteSpace(Smtp.Host) && !string.IsNullOrWhiteSpace(Smtp.To);

    public async Task SendAsync(AlertMessage message, CancellationToken ct = default)
    {
        var mail = new MimeMessage();
        mail.From.Add(MailboxAddress.Parse(Smtp.From));
        foreach (var to in Smtp.To!.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            mail.To.Add(MailboxAddress.Parse(to));
        mail.Subject = $"[SiteWatch] {message.Title}";
        mail.Body = new BodyBuilder
        {
            TextBody = $"{message.Body}\n\n{message.Url}",
            HtmlBody = $"""
                <div style="font-family:system-ui,sans-serif;max-width:520px">
                  <h2 style="margin:0 0 8px">{System.Net.WebUtility.HtmlEncode(message.Title)}</h2>
                  <p style="color:#444">{System.Net.WebUtility.HtmlEncode(message.Body)}</p>
                  <a href="{message.Url}" style="color:#6366f1">{message.Url}</a>
                  <p style="color:#999;font-size:12px;margin-top:24px">Enviado por SiteWatch</p>
                </div>
                """
        }.ToMessageBody();

        using var client = new SmtpClient();
        await client.ConnectAsync(Smtp.Host, Smtp.Port, Smtp.UseStartTls ? SecureSocketOptions.StartTlsWhenAvailable : SecureSocketOptions.Auto, ct);
        if (!string.IsNullOrEmpty(Smtp.Username))
            await client.AuthenticateAsync(Smtp.Username, Smtp.Password, ct);
        await client.SendAsync(mail, ct);
        await client.DisconnectAsync(true, ct);
    }
}
