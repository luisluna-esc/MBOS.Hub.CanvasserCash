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
public class TeamsController : ControllerBase
{
    private readonly ITeamService _service;

    public TeamsController(ITeamService service)
    {
        _service = service;
    }

    [Authorize(Policy = "team.view")]
    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] PaginationQueryFilter pagination, [FromQuery] TeamQueryFilter filter)
    {
        var result = await _service.GetAllTeams(pagination, filter);
        return StatusCode((int)result.StatusCode, result);
    }

    [Authorize(Policy = "team.manage")]
    [Authorize(Roles = AppRoles.Admins)]
    [HttpPost]
    public async Task<IActionResult> Insert([FromBody] TeamDto dto)
    {
        var result = await _service.InsertTeam(dto);
        return StatusCode((int)result.StatusCode, result);
    }

    [Authorize(Policy = "team.manage")]
    [Authorize(Roles = AppRoles.Admins)]
    [HttpPut("{id}")]
    public async Task<IActionResult> Update(long id, [FromBody] TeamDto dto)
    {
        var result = await _service.UpdateTeam(id, dto);
        return StatusCode((int)result.StatusCode, result);
    }

    [Authorize(Policy = "team.manage")]
    [Authorize(Roles = AppRoles.Admins)]
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(long id)
    {
        var result = await _service.DeleteTeam(id);
        return StatusCode((int)result.StatusCode, result);
    }
}
