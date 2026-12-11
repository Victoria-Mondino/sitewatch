using Microsoft.AspNetCore.Mvc;
using SiteWatch.Core.Dtos;
using SiteWatch.Core.Interfaces;

namespace SiteWatch.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController(IAuthService auth) : ControllerBase
{
    /// <summary>Exchanges admin credentials for a JWT.</summary>
    [HttpPost("login")]
    [ProducesResponseType<LoginResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Login(LoginRequest request, CancellationToken ct)
    {
        var result = await auth.LoginAsync(request, ct);
        return result is null
            ? Problem(statusCode: StatusCodes.Status401Unauthorized, title: "Invalid credentials")
            : Ok(result);
    }
}
