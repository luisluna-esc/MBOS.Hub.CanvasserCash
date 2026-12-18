using CanvasserCash.Application.Interfaces.Campaigns;
using CanvasserCash.core.QueryFilters.Campaigns;
using CanvasserCash.core.QueryFilters.Pagination;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CanvasserCash.Web.Controllers;

/// <summary>Cuenta individual, ranking por equipos, dashboard y su descarga en Excel.</summary>
[ApiController]
[Route("api/[controller]")]
public class AccountsController : ControllerBase
{
    private const string ExcelMime = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
    private readonly IAccountService _service;

    public AccountsController(IAccountService service)
    {
        _service = service;
    }

    [Authorize(Policy = "account.view")]
    [HttpGet]
    public async Task<IActionResult> GetAccounts([FromQuery] PaginationQueryFilter pagination, [FromQuery] AccountQueryFilter filter)
    {
        var result = await _service.GetAccounts(pagination, filter);
        return StatusCode((int)result.StatusCode, result);
    }

    [Authorize(Policy = "account.view")]
    [HttpGet("{canvasserId}")]
    public async Task<IActionResult> GetAccountDetail(long canvasserId)
    {
        var result = await _service.GetAccountDetail(canvasserId);
        return StatusCode((int)result.StatusCode, result);
    }

    [Authorize(Policy = "account.view")]
    [HttpGet("ranking")]
    public async Task<IActionResult> GetRanking([FromQuery] AccountQueryFilter filter)
    {
        var result = await _service.GetTeamRanking(filter);
        return StatusCode((int)result.StatusCode, result);
    }

    [Authorize(Policy = "account.view")]
    [HttpGet("dashboard")]
    public async Task<IActionResult> GetDashboard([FromQuery] AccountQueryFilter filter)
    {
        var result = await _service.GetDashboard(filter);
        return StatusCode((int)result.StatusCode, result);
    }

    [Authorize(Policy = "account.view")]
    [HttpGet("excel")]
    public async Task<IActionResult> GetAccountsExcel([FromQuery] AccountQueryFilter filter) =>
        File(await _service.ExportAccountsExcel(filter), ExcelMime, "cuenta-individual.xlsx");

    [Authorize(Policy = "account.view")]
    [HttpGet("ranking/excel")]
    public async Task<IActionResult> GetRankingExcel([FromQuery] AccountQueryFilter filter) =>
        File(await _service.ExportRankingExcel(filter), ExcelMime, "ranking-equipos.xlsx");
}
