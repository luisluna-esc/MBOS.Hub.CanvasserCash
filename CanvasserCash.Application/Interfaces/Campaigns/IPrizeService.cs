using CanvasserCash.Application.Dtos.Campaigns;
using CanvasserCash.core.Entities.ResponseApi.DisplayFormat;
using CanvasserCash.core.QueryFilters.Campaigns;
using CanvasserCash.core.QueryFilters.Pagination;

namespace CanvasserCash.Application.Interfaces.Campaigns;

public interface IPrizeService
{
    Task<ResponseGetObject> GetAllPrizes(PaginationQueryFilter pagination, PrizeQueryFilter filter);
    Task<ResponsePost> InsertPrize(PrizeDto dto);
    Task<ResponsePost> UpdatePrize(long id, PrizeDto dto);
    Task<ResponsePost> DeletePrize(long id);
}
