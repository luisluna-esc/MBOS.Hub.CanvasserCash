using CanvasserCash.Application.Dtos.Campaigns;
using CanvasserCash.core.Entities.ResponseApi.DisplayFormat;
using CanvasserCash.core.QueryFilters.Campaigns;
using CanvasserCash.core.QueryFilters.Pagination;

namespace CanvasserCash.Application.Interfaces.Campaigns;

public interface IRedemptionService
{
    Task<ResponseGetObject> GetAllRedemptions(PaginationQueryFilter pagination, RedemptionQueryFilter filter);
    Task<ResponsePost> InsertRedemption(RedemptionDto dto);
    Task<ResponsePost> DeleteRedemption(long id);
}
