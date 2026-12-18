using CanvasserCash.Application.Dtos.Security;
using CanvasserCash.core.Entities.ResponseApi.DisplayFormat;
using CanvasserCash.core.QueryFilters.Pagination;
using CanvasserCash.core.QueryFilters.Security;

namespace CanvasserCash.Application.Interfaces.Security;

public interface IPermissionService
{
    Task<ResponseGetObject> GetAllPermissions(PaginationQueryFilter paginationQueryFilter, PermissionQueryFilter permissionQueryFilter);
    Task<ResponsePost> InsertPermission(PermissionDto permissionDto);
    Task<ResponsePost> UpdatePermission(long id, PermissionDto permissionDto);
    Task<ResponsePost> DeletePermission(long id);
}