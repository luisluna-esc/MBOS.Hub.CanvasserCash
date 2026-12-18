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
public class RedemptionsController : ControllerBase
{
    private readonly IRedemptionService _service;

    public RedemptionsController(IRedemptionService service)
    {
        _service = service;
    }

    [Authorize(Policy = "redemption.view")]
    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] PaginationQueryFilter pagination, [FromQuery] RedemptionQueryFilter filter)
    {
        var result = await _service.GetAllRedemptions(pagination, filter);
        return StatusCode((int)result.StatusCode, result);
    }

    // Los canjes los registra solo el Administrador.
    [Authorize(Policy = "redemption.manage")]
    [Authorize(Roles = AppRoles.Admins)]
    [HttpPost]
    public async Task<IActionResult> Insert([FromBody] RedemptionDto dto)
    {
        var result = await _service.InsertRedemption(dto);
        return StatusCode((int)result.StatusCode, result);
    }

    [Authorize(Policy = "redemption.manage")]
    [Authorize(Roles = AppRoles.Admins)]
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(long id)
    {
        var result = await _service.DeleteRedemption(id);
        return StatusCode((int)result.StatusCode, result);
    }
}
