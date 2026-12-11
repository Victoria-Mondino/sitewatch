namespace SiteWatch.Core.Entities;

/// <summary>One probe result. High-volume table, indexed by (SiteId, CheckedAt).</summary>
public class Check
{
    public long Id { get; set; }
    public int SiteId { get; set; }
    public Site? Site { get; set; }
    public DateTime CheckedAt { get; set; }
    public bool IsUp { get; set; }
    public int? StatusCode { get; set; }
    public int ResponseTimeMs { get; set; }
    public string? Error { get; set; }
}
