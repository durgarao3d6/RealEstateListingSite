using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.RateLimiting;
using Logili.Application.Tracking;
using Logili.Contracts.Tracking;
using System.Security.Cryptography;

namespace Logili.Tracking.Api.Controllers;
[ApiController]
[Route("events"), EnableRateLimiting("events"), RequestSizeLimit(4096)]
public sealed class ActivityController(ActivityHandler handler, IDataProtectionProvider provider) : ControllerBase
{
    private readonly IDataProtector protector = provider.CreateProtector("Logili.analytics.v1");
    private bool Safe => Request.Headers["X-Logili"] == "1" && Request.Headers["Sec-Fetch-Site"] != "cross-site";

    private Guid? Grant()
    {
        try
        {
            if (Safe && Request.Cookies["lg_grant"] is string raw && Guid.TryParse(protector.Unprotect(raw), out var id))
                return id;
        }
        catch (CryptographicException)
        {
        }

        return null;
    }

    [HttpPost("allow")]
    public async Task<IActionResult> Allow()
    {
        if (!Safe)
            return BadRequest();
        if (Grant() is Guid previous) await handler.Withdraw(previous);
        var id = await handler.Allow();
        Response.Cookies.Append("lg_grant", protector.Protect(id.ToString()), new CookieOptions { Path = "/events", HttpOnly = true, SameSite = SameSiteMode.Strict, Secure = Request.IsHttps, MaxAge = TimeSpan.FromDays(30) });

        return NoContent();
    }

    [HttpPost("withdraw")]
    public async Task<IActionResult> Withdraw()
    {
        if (!Safe)
            return BadRequest();
        if (Grant()is Guid id)
            await handler.Withdraw(id);
        Response.Cookies.Delete("lg_grant", new CookieOptions { Path = "/events" });
        return NoContent();
    }

    [HttpPost("share")]
    public async Task<IActionResult> Share()
    {
        if (Grant()is not Guid id)
            return Unauthorized();
        var reference = await handler.Share(id);
        return reference == null ? NotFound() : Ok(new { reference });
    }

    [HttpPost("record")]
    public async Task<IActionResult> Record(EventRequest body)
    {
        if (Grant()is not Guid id)
            return Unauthorized();
        var detail = body.Kind == "search" ? string.Join(" · ", new string? [] { body.City is "Vijayawada" or "Rajahmundry" ? body.City : null, body.Locality is "Patamata" or "Benz Circle" or "Poranki" or "Danavaipeta" or "Morampudi" or "Prakash Nagar" ? body.Locality : null, body.Type is "House" or "Villa" or "Apartment" ? body.Type : null, body.Beds is >= 1 and <= 12 ? $"{body.Beds} BHK" : null, body.Max is> 0 and <= 100000000000 ? $"up to INR {body.Max}" : null }.Where(x => x != null)) : "";
        return await handler.Record(id, new(body.EventId, body.Kind, body.HomeId, body.Seconds, detail)) ? Accepted() : BadRequest();
    }
}
