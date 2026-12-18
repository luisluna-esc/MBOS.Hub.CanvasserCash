using CanvasserCash.Application.Dtos.Campaigns;
using CanvasserCash.Application.Interfaces.Campaigns;
using CanvasserCash.Application.Services;
using CanvasserCash.core.QueryFilters.Campaigns;
using CanvasserCash.core.QueryFilters.Pagination;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CanvasserCash.Web.Controllers;

[ApiController]
[Route("api/[controller]")]
public class CanvassersController : ControllerBase
{
    private readonly ICanvasserService _service;

    public CanvassersController(ICanvasserService service)
    {
        _service = service;
    }

    [Authorize(Policy = "canvasser.view")]
    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] PaginationQueryFilter pagination, [FromQuery] CanvasserQueryFilter filter)
    {
        var result = await _service.GetAllCanvassers(pagination, filter);
        return StatusCode((int)result.StatusCode, result);
    }

    [Authorize(Policy = "canvasser.manage")]
    [HttpPost]
    public async Task<IActionResult> Insert([FromBody] CanvasserDto dto)
    {
        var result = await _service.InsertCanvasser(dto);
        return StatusCode((int)result.StatusCode, result);
    }

    [Authorize(Policy = "canvasser.manage")]
    [HttpPut("{id}")]
    public async Task<IActionResult> Update(long id, [FromBody] CanvasserDto dto)
    {
        var result = await _service.UpdateCanvasser(id, dto);
        return StatusCode((int)result.StatusCode, result);
    }

    [Authorize(Policy = "canvasser.manage")]
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(long id)
    {
        var result = await _service.DeleteCanvasser(id);
        return StatusCode((int)result.StatusCode, result);
    }
}
