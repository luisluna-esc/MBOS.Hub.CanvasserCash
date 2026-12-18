using CanvasserCash.Application.Interfaces.Audit;
using CanvasserCash.core.QueryFilters.Audit;
using CanvasserCash.core.QueryFilters.Pagination;
using CanvasserCash.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CanvasserCash.Web.Controllers;

[ApiController]
[Route("api/[controller]")]
// Solo administradores: el permiso "trabajo" del líder cubre todas las políticas, así que el rol es el que cierra la puerta.
[Authorize(Roles = AppRoles.Admins)]
public class AuditLogsController : ControllerBase
{
    private readonly IAuditLogService _auditLogService;

    public AuditLogsController(IAuditLogService auditLogService)
    {
        _auditLogService = auditLogService;
    }

    [Authorize(Policy = "audit_log.view")]
    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] PaginationQueryFilter paginationQueryFilter, [FromQuery] AuditLogQueryFilter auditLogQueryFilter)
    {
        var result = await _auditLogService.GetAllAuditLogs(paginationQueryFilter, auditLogQueryFilter);
        return StatusCode((int)result.StatusCode, result);
    }
}