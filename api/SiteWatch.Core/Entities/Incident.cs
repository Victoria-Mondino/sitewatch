namespace SiteWatch.Core.Entities;

/// <summary>Downtime window. Open while EndedAt is null.</summary>
public class Incident
{
    public int Id { get; set; }
    public int SiteId { get; set; }
    public Site? Site { get; set; }
    public DateTime StartedAt { get; set; }
    public DateTime? EndedAt { get; set; }
    public int? DurationSeconds { get; set; }
    public string Cause { get; set; } = string.Empty;

    public bool IsOpen => EndedAt is null;
}
