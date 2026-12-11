using System.Text.RegularExpressions;

namespace SiteWatch.Core.Seo;

public record WordPressInfo(bool IsWordPress, string? Version);

/// <summary>Detects WordPress from markup and response headers.</summary>
public static partial class WordPressDetector
{
    public static WordPressInfo Detect(string html, IEnumerable<KeyValuePair<string, IEnumerable<string>>>? headers = null)
    {
        html ??= string.Empty;
        // <meta name="generator" content="WordPress 6.4.2"> (attribute order varies)
        foreach (Match meta in MetaGeneratorRegex().Matches(html))
        {
            var wp = WordPressVersionRegex().Match(meta.Value);
            if (wp.Success)
                return new(true, wp.Groups["v"].Success ? wp.Groups["v"].Value : null);
        }

        var markers = html.Contains("/wp-content/", StringComparison.OrdinalIgnoreCase)
                      || html.Contains("/wp-includes/", StringComparison.OrdinalIgnoreCase)
                      || html.Contains("wp-json", StringComparison.OrdinalIgnoreCase);

        var headerHit = headers?.Any(h =>
            h.Key.Equals("Link", StringComparison.OrdinalIgnoreCase) && h.Value.Any(v => v.Contains("api.w.org"))
            || h.Key.StartsWith("X-WP", StringComparison.OrdinalIgnoreCase)) ?? false;

        return new(markers || headerHit, null);
    }

    [GeneratedRegex("<meta[^>]*generator[^>]*>", RegexOptions.IgnoreCase)]
    private static partial Regex MetaGeneratorRegex();

    [GeneratedRegex("WordPress\\s*(?<v>[0-9][0-9.]*)?", RegexOptions.IgnoreCase)]
    private static partial Regex WordPressVersionRegex();
}
