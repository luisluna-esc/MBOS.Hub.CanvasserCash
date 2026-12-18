using CanvasserCash.core.Entities.ResponseApi.DisplayFormat;
using CanvasserCash.core.QueryFilters.Audit;
using CanvasserCash.core.QueryFilters.Pagination;

namespace CanvasserCash.Application.Interfaces.Audit;

public interface IAuditLogService
{
    Task<ResponseGetObject> GetAllAuditLogs(PaginationQueryFilter paginationQueryFilter, AuditLogQueryFilter auditLogQueryFilter);
}