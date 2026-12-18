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
public class CampaignsController : ControllerBase
{
    private readonly ICampaignService _service;

    public CampaignsController(ICampaignService service)
    {
        _service = service;
    }

    [Authorize(Policy = "campaign.view")]
    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] PaginationQueryFilter pagination, [FromQuery] CampaignQueryFilter filter)
    {
        var result = await _service.GetAllCampaigns(pagination, filter);
        return StatusCode((int)result.StatusCode, result);
    }

    [Authorize(Policy = "campaign.view")]
    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(long id)
    {
        var result = await _service.GetCampaign(id);
        return StatusCode((int)result.StatusCode, result);
    }

    [Authorize(Policy = "campaign.manage")]
    [Authorize(Roles = AppRoles.Admins)]
    [HttpPost]
    public async Task<IActionResult> Insert([FromBody] CampaignDto dto)
    {
        var result = await _service.InsertCampaign(dto);
        return StatusCode((int)result.StatusCode, result);
    }

    [Authorize(Policy = "campaign.manage")]
    [Authorize(Roles = AppRoles.Admins)]
    [HttpPut("{id}")]
    public async Task<IActionResult> Update(long id, [FromBody] CampaignDto dto)
    {
        var result = await _service.UpdateCampaign(id, dto);
        return StatusCode((int)result.StatusCode, result);
    }

    [Authorize(Policy = "campaign.manage")]
    [Authorize(Roles = AppRoles.Admins)]
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(long id)
    {
        var result = await _service.DeleteCampaign(id);
        return StatusCode((int)result.StatusCode, result);
    }
}
