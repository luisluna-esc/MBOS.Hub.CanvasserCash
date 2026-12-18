using CanvasserCash.Application.Dtos.Campaigns;
using CanvasserCash.core.Entities.ResponseApi.DisplayFormat;
using CanvasserCash.core.QueryFilters.Campaigns;
using CanvasserCash.core.QueryFilters.Pagination;

namespace CanvasserCash.Application.Interfaces.Campaigns;

public interface IDailyReportService
{
    Task<ResponseGetObject> GetAllDailyReports(PaginationQueryFilter pagination, DailyReportQueryFilter filter);
    Task<ResponsePost> InsertDailyReport(DailyReportDto dto);
    Task<ResponsePost> UpdateDailyReport(long id, DailyReportDto dto);
    Task<ResponsePost> DeleteDailyReport(long id);
}
