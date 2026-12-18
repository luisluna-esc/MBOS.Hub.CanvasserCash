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
public class PrizesController : ControllerBase
{
    private readonly IPrizeService _service;

    public PrizesController(IPrizeService service)
    {
        _service = service;
    }

    [Authorize(Policy = "prize.view")]
    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] PaginationQueryFilter pagination, [FromQuery] PrizeQueryFilter filter)
    {
        var result = await _service.GetAllPrizes(pagination, filter);
        return StatusCode((int)result.StatusCode, result);
    }

    [Authorize(Policy = "prize.manage")]
    [Authorize(Roles = AppRoles.Admins)]
    [HttpPost]
    public async Task<IActionResult> Insert([FromBody] PrizeDto dto)
    {
        var result = await _service.InsertPrize(dto);
        return StatusCode((int)result.StatusCode, result);
    }

    [Authorize(Policy = "prize.manage")]
    [Authorize(Roles = AppRoles.Admins)]
    [HttpPut("{id}")]
    public async Task<IActionResult> Update(long id, [FromBody] PrizeDto dto)
    {
        var result = await _service.UpdatePrize(id, dto);
        return StatusCode((int)result.StatusCode, result);
    }

    [Authorize(Policy = "prize.manage")]
    [Authorize(Roles = AppRoles.Admins)]
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(long id)
    {
        var result = await _service.DeletePrize(id);
        return StatusCode((int)result.StatusCode, result);
    }
}
