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
public class RolesController : ControllerBase
{
    private readonly IRoleService _roleService;
    private readonly IRolePermissionService _rolePermissionService;
    private readonly IRoleMenuService _roleMenuService;

    public RolesController(IRoleService roleService, IRolePermissionService rolePermissionService, IRoleMenuService roleMenuService)
    {
        _roleService = roleService;
        _rolePermissionService = rolePermissionService;
        _roleMenuService = roleMenuService;
    }

    [Authorize(Policy = "role.view")]
    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] PaginationQueryFilter paginationQueryFilter, [FromQuery] RoleQueryFilter roleQueryFilter)
    {
        var result = await _roleService.GetAllRoles(paginationQueryFilter, roleQueryFilter);
        return StatusCode((int)result.StatusCode, result);
    }

    [Authorize(Policy = "role.manage")]
    [HttpPost]
    public async Task<IActionResult> Insert([FromBody] RoleDto roleDto)
    {
        var result = await _roleService.InsertRole(roleDto);
        return StatusCode((int)result.StatusCode, result);
    }

    [Authorize(Policy = "role.manage")]
    [HttpPut("{id}")]
    public async Task<IActionResult> Update(long id, [FromBody] RoleDto roleDto)
    {
        var result = await _roleService.UpdateRole(id, roleDto);
        return StatusCode((int)result.StatusCode, result);
    }

    [Authorize(Policy = "role.manage")]
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(long id)
    {
        var result = await _roleService.DeleteRole(id);
        return StatusCode((int)result.StatusCode, result);
    }

    [Authorize(Policy = "role.view")]
    [HttpGet("{id}/permissions")]
    public async Task<IActionResult> GetPermissions(long id)
    {
        var result = await _rolePermissionService.GetPermissionsByRole(id);
        return StatusCode((int)result.StatusCode, result);
    }

    [Authorize(Policy = "role.manage")]
    [HttpPost("{id}/permissions/{permissionId}")]
    public async Task<IActionResult> AssignPermission(long id, long permissionId)
    {
        var result = await _rolePermissionService.AssignPermission(id, permissionId);
        return StatusCode((int)result.StatusCode, result);
    }

    [Authorize(Policy = "role.manage")]
    [HttpDelete("{id}/permissions/{permissionId}")]
    public async Task<IActionResult> RemovePermission(long id, long permissionId)
    {
        var result = await _rolePermissionService.RemovePermission(id, permissionId);
        return StatusCode((int)result.StatusCode, result);
    }

    [Authorize(Policy = "role.view")]
    [HttpGet("{id}/menus")]
    public async Task<IActionResult> GetMenus(long id)
    {
        var result = await _roleMenuService.GetMenusByRole(id);
        return StatusCode((int)result.StatusCode, result);
    }

    [Authorize(Policy = "role.manage")]
    [HttpPost("{id}/menus/{menuId}")]
    public async Task<IActionResult> AssignMenu(long id, long menuId)
    {
        var result = await _roleMenuService.AssignMenu(id, menuId);
        return StatusCode((int)result.StatusCode, result);
    }

    [Authorize(Policy = "role.manage")]
    [HttpDelete("{id}/menus/{menuId}")]
    public async Task<IActionResult> RemoveMenu(long id, long menuId)
    {
        var result = await _roleMenuService.RemoveMenu(id, menuId);
        return StatusCode((int)result.StatusCode, result);
    }
}