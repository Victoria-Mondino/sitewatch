using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SiteWatch.Core.Dtos;
using SiteWatch.Core.Interfaces;

namespace SiteWatch.Api.Controllers;

[ApiController]
[Authorize]
[Route("api")]
public class DashboardController(IStatsService stats) : ControllerBase
{
    /// <summary>KPIs, 24 h response time series, 90-day uptime and recent incidents.</summary>
    [HttpGet("dashboard")]
    public Task<DashboardDto> Get(CancellationToken ct) => stats.GetDashboardAsync(ct);

    [HttpGet("incidents")]
    public Task<IReadOnlyList<IncidentDto>> Incidents([FromQuery] int limit = 50, CancellationToken ct = default) =>
        stats.GetIncidentsAsync(null, limit, ct);
}
