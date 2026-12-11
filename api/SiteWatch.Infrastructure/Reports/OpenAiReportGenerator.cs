using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Options;
using SiteWatch.Core.Interfaces;

namespace SiteWatch.Infrastructure.Reports;

/// <summary>Same report via OpenAI Chat Completions (plain HTTP, no extra dependency).</summary>
public class OpenAiReportGenerator(IHttpClientFactory factory, IOptions<AiOptions> options) : IReportGenerator
{
    public string Provider => "openai";
    public bool IsConfigured => !string.IsNullOrWhiteSpace(options.Value.OpenAiApiKey);

    public async Task<string> GenerateAsync(ReportContext context, CancellationToken ct = default)
    {
        var http = factory.CreateClient(nameof(OpenAiReportGenerator));
        using var request = new HttpRequestMessage(HttpMethod.Post, "https://api.openai.com/v1/chat/completions")
        {
            Content = JsonContent.Create(new
            {
                model = options.Value.OpenAiModel,
                messages = new object[]
                {
                    new { role = "system", content = ReportPrompt.System },
                    new { role = "user", content = ReportPrompt.User(context) }
                }
            })
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", options.Value.OpenAiApiKey);

        using var response = await http.SendAsync(request, ct);
        response.EnsureSuccessStatusCode();
        using var json = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync(ct), cancellationToken: ct);
        var text = json.RootElement.GetProperty("choices")[0].GetProperty("message").GetProperty("content").GetString()?.Trim();
        return string.IsNullOrEmpty(text) ? throw new InvalidOperationException("Empty response from OpenAI.") : text;
    }
}
