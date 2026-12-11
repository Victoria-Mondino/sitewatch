using System.Diagnostics;
using System.Text;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SiteWatch.Core.Interfaces;
using SiteWatch.Core.Seo;

namespace SiteWatch.Infrastructure.Checks;

public class WorkerOptions
{
    public const string Section = "Worker";
    public bool Enabled { get; set; } = true;
    public int PollSeconds { get; set; } = 15;
    public int MaxParallel { get; set; } = 4;
    public int TimeoutSeconds { get; set; } = 15;
}

/// <summary>HTTP probe: status, latency, SEO and WordPress fingerprint, plus SSL in parallel.</summary>
public class HttpSiteChecker(IHttpClientFactory factory, ISslInspector ssl, IOptions<WorkerOptions> options, ILogger<HttpSiteChecker> logger) : ISiteChecker
{
    public const string ClientName = "checker";
    private const int MaxHtmlBytes = 2 * 1024 * 1024;

    public async Task<CheckResult> CheckAsync(string url, CancellationToken ct = default)
    {
        var uri = new Uri(url);
        var sslTask = ssl.GetExpiryAsync(uri, ct);

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(TimeSpan.FromSeconds(options.Value.TimeoutSeconds));

        var sw = Stopwatch.StartNew();
        try
        {
            var client = factory.CreateClient(ClientName);
            using var response = await client.GetAsync(uri, HttpCompletionOption.ResponseHeadersRead, timeout.Token);
            // Time to first byte is what users perceive as "response time"
            var elapsed = (int)sw.ElapsedMilliseconds;
            var code = (int)response.StatusCode;
            var isUp = code is >= 200 and < 400;

            SeoReport? seo = null;
            WordPressInfo? wp = null;
            var isHtml = response.Content.Headers.ContentType?.MediaType?.Contains("html", StringComparison.OrdinalIgnoreCase) ?? false;
            if (isUp && isHtml)
            {
                var html = await ReadLimitedAsync(response.Content, timeout.Token);
                seo = SeoAnalyzer.Analyze(html);
                wp = WordPressDetector.Detect(html, response.Headers);
            }

            return new CheckResult(isUp, code, elapsed, isUp ? null : $"HTTP {code} {response.ReasonPhrase}", await sslTask, seo, wp);
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            return new CheckResult(false, null, (int)sw.ElapsedMilliseconds, $"Timeout después de {options.Value.TimeoutSeconds} s", await sslTask, null, null);
        }
        catch (HttpRequestException ex)
        {
            logger.LogDebug(ex, "Check failed for {Url}", url);
            var message = ex.GetBaseException().Message;
            return new CheckResult(false, null, (int)sw.ElapsedMilliseconds, Truncate(message, 300), await sslTask, null, null);
        }
    }

    private static async Task<string> ReadLimitedAsync(HttpContent content, CancellationToken ct)
    {
        await using var stream = await content.ReadAsStreamAsync(ct);
        var buffer = new byte[81920];
        using var ms = new MemoryStream();
        int read;
        while (ms.Length < MaxHtmlBytes && (read = await stream.ReadAsync(buffer, ct)) > 0)
            ms.Write(buffer, 0, read);
        // HttpClient decodes gzip/br; most sites are UTF-8
        return Encoding.UTF8.GetString(ms.GetBuffer(), 0, (int)ms.Length);
    }

    private static string Truncate(string value, int max) => value.Length <= max ? value : value[..max];
}
