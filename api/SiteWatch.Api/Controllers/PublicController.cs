using Microsoft.AspNetCore.Cors;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using SiteWatch.Core.Dtos;
using SiteWatch.Core.Interfaces;

namespace SiteWatch.Api.Controllers;

/// <summary>Anonymous endpoints: client status pages and the embeddable badge.</summary>
[ApiController]
[Route("api/public")]
[EnableCors("public")]
public class PublicController(IStatsService stats) : ControllerBase
{
    [HttpGet("status/{clientSlug}")]
    [OutputCache(Duration = 30)]
    public Task<PublicStatusPageDto> Status(string clientSlug, CancellationToken ct) => stats.GetPublicStatusAsync(clientSlug, ct);

    [HttpGet("badge/{siteId:int}")]
    [OutputCache(Duration = 60)]
    public Task<BadgeDto> Badge(int siteId, CancellationToken ct) => stats.GetBadgeAsync(siteId, ct);
}
