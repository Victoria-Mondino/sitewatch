namespace SiteWatch.Core.Common;

public static class Uptime
{
    /// <summary>Percentage rounded to 3 decimals; null when there is no data.</summary>
    public static double? Percent(int upChecks, int totalChecks) =>
        totalChecks == 0 ? null : Math.Round(upChecks * 100.0 / totalChecks, 3);
}
