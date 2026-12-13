using Logili.Contracts.Operations;
using Microsoft.AspNetCore.Mvc;

namespace Logili.Tracking.Api.Controllers;

[ApiController]
[Route("health")]
public sealed class HealthController : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<LivenessResponse>(StatusCodes.Status200OK)]
    public ActionResult<LivenessResponse> Get()
    {
        return Ok(new LivenessResponse("Logili.Tracking.Api", "alive"));
    }
}
