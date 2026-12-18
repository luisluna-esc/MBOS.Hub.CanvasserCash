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
public class DailyReportsController : ControllerBase
{
    private readonly IDailyReportService _service;

    public DailyReportsController(IDailyReportService service)
    {
        _service = service;
    }

    [Authorize(Policy = "daily_report.view")]
    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] PaginationQueryFilter pagination, [FromQuery] DailyReportQueryFilter filter)
    {
        var result = await _service.GetAllDailyReports(pagination, filter);
        return StatusCode((int)result.StatusCode, result);
    }

    [Authorize(Policy = "daily_report.manage")]
    [HttpPost]
    public async Task<IActionResult> Insert([FromBody] DailyReportDto dto)
    {
        var result = await _service.InsertDailyReport(dto);
        return StatusCode((int)result.StatusCode, result);
    }

    [Authorize(Policy = "daily_report.manage")]
    [HttpPut("{id}")]
    public async Task<IActionResult> Update(long id, [FromBody] DailyReportDto dto)
    {
        var result = await _service.UpdateDailyReport(id, dto);
        return StatusCode((int)result.StatusCode, result);
    }

    [Authorize(Policy = "daily_report.manage")]
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(long id)
    {
        var result = await _service.DeleteDailyReport(id);
        return StatusCode((int)result.StatusCode, result);
    }
}
