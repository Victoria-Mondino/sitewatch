using System.Net.Security;
using System.Net.Sockets;
using System.Security.Cryptography.X509Certificates;
using Microsoft.Extensions.Logging;
using SiteWatch.Core.Interfaces;

namespace SiteWatch.Infrastructure.Checks;

/// <summary>Opens a TLS handshake to read the certificate expiry date.</summary>
public class SslInspector(ILogger<SslInspector> logger) : ISslInspector
{
    public async Task<DateTime?> GetExpiryAsync(Uri uri, CancellationToken ct = default)
    {
        if (uri.Scheme != Uri.UriSchemeHttps) return null;
        try
        {
            using var tcp = new TcpClient();
            await tcp.ConnectAsync(uri.Host, uri.Port, ct);
            X509Certificate2? cert = null;
            await using var ssl = new SslStream(tcp.GetStream(), false, (_, c, _, _) =>
            {
                // Accept anything here: we only want to read the date, validity is reported via HTTP check
                if (c is not null) cert = new X509Certificate2(c);
                return true;
            });
            await ssl.AuthenticateAsClientAsync(new SslClientAuthenticationOptions { TargetHost = uri.Host }, ct);
            return cert?.NotAfter.ToUniversalTime();
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogDebug(ex, "SSL inspection failed for {Host}", uri.Host);
            return null;
        }
    }
}
