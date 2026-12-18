using CanvasserCash.core.Entities.ResponseApi.DisplayFormat;

namespace CanvasserCash.Application.Interfaces.Security;

public interface IRolePermissionService
{
    Task<ResponseGetObject> GetPermissionsByRole(long roleId);
    Task<ResponsePost> AssignPermission(long roleId, long permissionId);
    Task<ResponsePost> RemovePermission(long roleId, long permissionId);
}