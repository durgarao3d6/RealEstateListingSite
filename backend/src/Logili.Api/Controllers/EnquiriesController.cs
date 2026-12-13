using Logili.Application.Enquiries;
using Logili.Contracts.Enquiries;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using System.Security.Cryptography;

namespace Logili.Api.Controllers;
[ApiController]
[Route("requests")]
[ResponseCache(NoStore = true)]
[EnableRateLimiting("forms")]
[RequestSizeLimit(4096)]
public sealed class EnquiriesController(SubmitHandler handler, IDataProtectionProvider provider) : ControllerBase
{
    private readonly ITimeLimitedDataProtector protector = provider.CreateProtector("logili.form.v1").ToTimeLimitedDataProtector();
    private bool Safe => Request.Headers["X-Logili"] == "1" && Request.Headers["Sec-Fetch-Site"] != "cross-site";

    [HttpPost("form")]
    public IActionResult Form() => Safe ? Ok(new { scope = protector.Protect(Guid.NewGuid().ToString(), TimeSpan.FromMinutes(20)) }) : BadRequest();
    [HttpPost("submit")]
    public async Task<IActionResult> Submit(CallbackRequest r)
    {
        if (!Safe || !r.Permission || r.Key == Guid.Empty || r.Buyer.Trim().Length < 2)
            return BadRequest();
        Guid scope;
        try
        {
            scope = Guid.Parse(protector.Unprotect(r.Scope));
        }
        catch (CryptographicException)
        {
            return Unauthorized();
        }

        var receipt = await handler.Submit(new Enquiry(scope, r.Key, r.HomeId, r.Buyer.Trim(), r.Contact.Trim(), r.ShareRef));
        if (receipt == null)
            return NotFound();
        return receipt == Guid.Empty ? Conflict() : Ok(new { receipt, verified = false });
    }
}
