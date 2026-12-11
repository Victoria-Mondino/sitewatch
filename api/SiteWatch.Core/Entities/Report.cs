namespace SiteWatch.Core.Entities;

/// <summary>Generated client-facing report (AI or rule based).</summary>
public class Report
{
    public int Id { get; set; }
    public int SiteId { get; set; }
    public Site? Site { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public string Provider { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
}
