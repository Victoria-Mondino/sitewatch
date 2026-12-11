namespace SiteWatch.Core.Seo;

public enum SeoItemStatus
{
    Pass,
    Warning,
    Fail
}

public record SeoItem(string Key, string Label, SeoItemStatus Status, string Detail, int Weight);

/// <summary>Result of the basic on-page SEO audit. Score is 0-100.</summary>
public class SeoReport
{
    public int Score { get; set; }
    public string? Title { get; set; }
    public string? MetaDescription { get; set; }
    public int H1Count { get; set; }
    public string? Robots { get; set; }
    public string? Canonical { get; set; }
    public int TotalImages { get; set; }
    public int ImagesWithoutAlt { get; set; }
    public List<SeoItem> Items { get; set; } = new();
}
