using SiteWatch.Core.Seo;

namespace SiteWatch.Tests;

public class WordPressDetectorTests
{
    [Theory]
    [InlineData("<meta name=\"generator\" content=\"WordPress 6.4.2\" />", "6.4.2")]
    [InlineData("<meta content='WordPress 6.7' name='generator'>", "6.7")]
    public void Detects_version_from_generator(string html, string expected)
    {
        var info = WordPressDetector.Detect(html);
        Assert.True(info.IsWordPress);
        Assert.Equal(expected, info.Version);
    }

    [Fact]
    public void Detects_wp_content_without_version()
    {
        var info = WordPressDetector.Detect("<link rel='stylesheet' href='/wp-content/themes/x/style.css'>");
        Assert.True(info.IsWordPress);
        Assert.Null(info.Version);
    }

    [Fact]
    public void Detects_from_link_header()
    {
        var headers = new[] { new KeyValuePair<string, IEnumerable<string>>("Link", ["<https://x.com/wp-json/>; rel=\"https://api.w.org/\""]) };
        Assert.True(WordPressDetector.Detect("<html></html>", headers).IsWordPress);
    }

    [Fact]
    public void Non_wordpress_site()
    {
        var info = WordPressDetector.Detect("<meta name=\"generator\" content=\"Next.js\"><html></html>");
        Assert.False(info.IsWordPress);
    }
}
