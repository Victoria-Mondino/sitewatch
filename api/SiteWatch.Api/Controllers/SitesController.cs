using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SiteWatch.Core.Dtos;
using SiteWatch.Core.Interfaces;

namespace SiteWatch.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/sites")]
public class SitesController(ISiteService sites, IStatsService stats, ICheckRunner runner, IReportService reports) : ControllerBase
{
    [HttpGet]
    public Task<IReadOnlyList<SiteSummaryDto>> GetAll(CancellationToken ct) => sites.GetAllAsync(ct);

    [HttpGet("{id:int}")]
    public Task<SiteDetailDto> Get(int id, CancellationToken ct) => sites.GetByIdAsync(id, ct);

    [HttpPost]
    [ProducesResponseType<SiteDetailDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Create(SiteRequest request, CancellationToken ct)
    {
        var site = await sites.CreateAsync(request, ct);
        return CreatedAtAction(nameof(Get), new { id = site.Summary.Id }, site);
    }

    [HttpPut("{id:int}")]
    public Task<SiteDetailDto> Update(int id, SiteRequest request, CancellationToken ct) => sites.UpdateAsync(id, request, ct);

    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        await sites.DeleteAsync(id, ct);
        return NoContent();
    }

    /// <summary>Runs a check right now instead of waiting for the worker.</summary>
    [HttpPost("{id:int}/check")]
    public async Task<CheckDto> CheckNow(int id, CancellationToken ct)
    {
        var c = await runner.RunAsync(id, ct);
        return new CheckDto(c.CheckedAt, c.IsUp, c.StatusCode, c.ResponseTimeMs, c.Error);
    }

    /// <summary>Generates a plain-language client report (Claude/OpenAI when configured, rules otherwise).</summary>
    [HttpPost("{id:int}/report")]
    public Task<ReportDto> GenerateReport(int id, CancellationToken ct) => reports.GenerateAsync(id, ct);

    [HttpGet("{id:int}/reports")]
    public Task<IReadOnlyList<ReportDto>> Reports(int id, CancellationToken ct) => reports.GetHistoryAsync(id, ct);

    /// <summary>Average response time buckets (15 min up to 24 h, hourly beyond).</summary>
    [HttpGet("{id:int}/response-times")]
    public Task<IReadOnlyList<ResponseTimePointDto>> ResponseTimes(int id, [FromQuery] int hours = 24, CancellationToken ct = default) =>
        stats.GetResponseTimesAsync(id, hours, ct);

    /// <summary>Daily uptime for the GitHub-style bar.</summary>
    [HttpGet("{id:int}/uptime-daily")]
    public Task<IReadOnlyList<DailyUptimeDto>> UptimeDaily(int id, [FromQuery] int days = 90, CancellationToken ct = default) =>
        stats.GetDailyUptimeAsync([id], days, ct);

    [HttpGet("{id:int}/checks")]
    public Task<IReadOnlyList<CheckDto>> Checks(int id, [FromQuery] int limit = 50, CancellationToken ct = default) =>
        stats.GetRecentChecksAsync(id, limit, ct);

    [HttpGet("{id:int}/incidents")]
    public Task<IReadOnlyList<IncidentDto>> Incidents(int id, [FromQuery] int limit = 50, CancellationToken ct = default) =>
        stats.GetIncidentsAsync(id, limit, ct);
}
