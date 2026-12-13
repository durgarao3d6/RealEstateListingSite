using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.RateLimiting;
using Logili.Api.Staff;
using Logili.Contracts.Staff;

namespace Logili.Api.Controllers;
[ApiController]
[Route("staff-api")]
[ResponseCache(NoStore = true)]
public sealed class StaffSessionController(LocalAccess access, IAntiforgery csrf) : ControllerBase
{
    [HttpGet("session")]
    public IActionResult Session() => Ok(new { signedIn = access.Valid(User), token = csrf.GetAndStoreTokens(HttpContext).RequestToken });
    [HttpPost("login")]
    [EnableRateLimiting("login")]
    public async Task<IActionResult> Login(LoginRequest request)
    {
        if (!await csrf.IsRequestValidAsync(HttpContext))
            return BadRequest();
        return await access.Login(HttpContext, request.Password) ? NoContent() : Unauthorized();
    }

    [Authorize]
    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        if (!await csrf.IsRequestValidAsync(HttpContext))
            return BadRequest();
        await access.Logout(HttpContext);
        return NoContent();
    }
}
