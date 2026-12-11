namespace SiteWatch.Core.Entities;

/// <summary>Agency customer that owns one or more monitored sites.</summary>
public class Client
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    /// <summary>URL-friendly identifier used by the public status page.</summary>
    public string Slug { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public List<Site> Sites { get; set; } = new();
}
