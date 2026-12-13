using Microsoft.AspNetCore.Mvc;
using Logili.Application.Catalog;
using Logili.Contracts.Catalog;

namespace Logili.Api.Controllers.V1;
[ApiController]
[Route("api/v1/properties")]
public sealed class PropertiesController(SearchHomesHandler handler) : ControllerBase
{
    private static HomeResponse Map(Home h) => new(h.Id, h.Title, h.City, h.Locality, h.Kind, h.Beds, h.Sqft, h.Paise / 100m, h.Photo);
    [HttpGet]
    public async Task<SearchResponse> Search([FromQuery] SearchRequest input, CancellationToken ct)
    {
        var rows = await handler.Search(input.City, input.Locality, input.Kind, input.Beds, input.Max, input.Page, ct);
        return new(rows.Take(SearchHomesHandler.PageSize).Select(Map), rows.Count > SearchHomesHandler.PageSize);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<HomeResponse>> Get(int id, CancellationToken ct)
    {
        var home = await handler.Find(id, ct);
        return home == null ? NotFound() : Ok(Map(home));
    }
}
