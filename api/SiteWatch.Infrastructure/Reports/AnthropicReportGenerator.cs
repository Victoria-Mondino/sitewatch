using Anthropic;
using Anthropic.Models.Beta;
using Anthropic.Models.Beta.Messages;
using Microsoft.Extensions.Options;
using SiteWatch.Core.Interfaces;

namespace SiteWatch.Infrastructure.Reports;

public class AiOptions
{
    public const string Section = "Ai";
    public string? AnthropicApiKey { get; set; }
    public string AnthropicModel { get; set; } = "claude-opus-5-5";
    public string? OpenAiApiKey { get; set; }
    public string OpenAiModel { get; set; } = "gpt-4o-mini";
}

/// <summary>Client-facing report written by Claude through the official Anthropic SDK.</summary>
public class AnthropicReportGenerator(IOptions<AiOptions> options) : IReportGenerator
{
    public string Provider => "anthropic";
    public bool IsConfigured => !string.IsNullOrWhiteSpace(options.Value.AnthropicApiKey);

    public async Task<string> GenerateAsync(ReportContext context, CancellationToken ct = default)
    {
        var client = new AnthropicClient { ApiKey = options.Value.AnthropicApiKey };

        var response = await client.Beta.Messages.Create(new MessageCreateParams
        {
            Model = options.Value.AnthropicModel,
            MaxTokens = 16000,
            OutputConfig = new BetaOutputConfig { Effort = Effort.Medium },
            // On a policy decline the API re-serves the request with a suitable model in the same call
            Betas = [AnthropicBeta.ServerSideFallback2026_07_01],
            Fallbacks = new Default(),
            System = ReportPrompt.System,
            Messages = [new BetaUserMessageParam { Content = ReportPrompt.User(context) }],
        }, ct);

        if (response.StopReason == "refusal")
            throw new InvalidOperationException("Claude declined to generate the report.");

        var text = string.Concat(response.Content.Select(b => b.Value).OfType<BetaTextBlock>().Select(t => t.Text)).Trim();
        return text.Length > 0 ? text : throw new InvalidOperationException("Empty response from Claude.");
    }
}
