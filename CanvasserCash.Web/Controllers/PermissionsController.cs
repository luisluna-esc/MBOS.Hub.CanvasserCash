using CanvasserCash.Application.Dtos.Security;
using CanvasserCash.Application.Interfaces.Security;
using CanvasserCash.core.QueryFilters.Pagination;
using CanvasserCash.core.QueryFilters.Security;
using CanvasserCash.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CanvasserCash.Web.Controllers;

[ApiController]
[Route("api/[controller]")]
// Solo administradores: el permiso "trabajo" del líder cubre todas las políticas, así que el rol es el que cierra la puerta.
[Authorize(Roles = AppRoles.Admins)]
public class PermissionsController : ControllerBase
{
    private readonly IPermissionService _permissionService;

    public PermissionsController(IPermissionService permissionService)
    {
        _permissionService = permissionService;
    }

    [Authorize(Policy = "permission.view")]
    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] PaginationQueryFilter paginationQueryFilter, [FromQuery] PermissionQueryFilter permissionQueryFilter)
    {
        var result = await _permissionService.GetAllPermissions(paginationQueryFilter, permissionQueryFilter);
        return StatusCode((int)result.StatusCode, result);
    }

    [Authorize(Policy = "permission.manage")]
    [HttpPost]
    public async Task<IActionResult> Insert([FromBody] PermissionDto permissionDto)
    {
        var result = await _permissionService.InsertPermission(permissionDto);
        return StatusCode((int)result.StatusCode, result);
    }

    [Authorize(Policy = "permission.manage")]
    [HttpPut("{id}")]
    public async Task<IActionResult> Update(long id, [FromBody] PermissionDto permissionDto)
    {
        var result = await _permissionService.UpdatePermission(id, permissionDto);
        return StatusCode((int)result.StatusCode, result);
    }

    [Authorize(Policy = "permission.manage")]
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(long id)
    {
        var result = await _permissionService.DeletePermission(id);
        return StatusCode((int)result.StatusCode, result);
    }
}