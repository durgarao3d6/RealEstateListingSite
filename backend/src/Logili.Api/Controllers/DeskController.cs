using Logili.Application.Staff;
using Logili.Contracts.Staff;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Antiforgery;

namespace Logili.Api.Controllers;
[ApiController]
[Authorize]
[Route("staff-api")]
[ResponseCache(NoStore = true)]
public sealed class DeskController(DeskHandler desk, IAntiforgery csrf) : ControllerBase
{
    [HttpGet("inbox")]
    public async Task<IActionResult> Inbox(CancellationToken ct, int page = 0)
    {
        if (page < 0 || page > 100000)
            return BadRequest();
        var total = await desk.Count(ct);
        return Ok(new { total, items = await desk.Cases(page, ct), hasMore = (page + 1) * DeskHandler.Size < total });
    }

    [HttpGet("sessions")]
    public async Task<IActionResult> Sessions(Guid? id, CancellationToken ct)
    {
        var rows = await desk.Sessions(id, ct);
        return rows == null ? StatusCode(503) : Ok(rows);
    }

    [HttpPut("inbox/{id:guid}")]
    public async Task<IActionResult> Update(Guid id, UpdateRequest change)
    {
        if (!await csrf.IsRequestValidAsync(HttpContext))
            return BadRequest();
        return await desk.Update(id, change.Stage, change.Note ?? "") ? NoContent() : BadRequest();
    }
}
