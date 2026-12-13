using Microsoft.AspNetCore.Mvc;
using Logili.Application.Tracking;
using System.Security.Cryptography;
using System.Text;

namespace Logili.Tracking.Api.Controllers;
[ApiController]
[Route("internal"), ResponseCache(NoStore = true)]
public sealed class InternalController(ActivityHandler handler, IConfiguration config) : ControllerBase
{
    [HttpGet("sessions")]
    public async Task<IActionResult> Read(Guid? session, CancellationToken ct)
    {
        var key = config["BridgeKey"];
        if (key is not { Length: >= 32 } || !CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(key), Encoding.UTF8.GetBytes(Request.Headers["X-Bridge"].ToString())))
            return Unauthorized();
        var reference = Request.Headers["X-Session"].FirstOrDefault();
        if (reference != null && reference.Length != 64)
            return BadRequest();
        return Content(await handler.Read(session, reference, ct), "application/json");
    }
}
