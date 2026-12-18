using CanvasserCash.Application.Dtos.Campaigns;
using CanvasserCash.core.Entities.ResponseApi.DisplayFormat;
using CanvasserCash.core.QueryFilters.Campaigns;
using CanvasserCash.core.QueryFilters.Pagination;

namespace CanvasserCash.Application.Interfaces.Campaigns;

public interface ICanvasserService
{
    Task<ResponseGetObject> GetAllCanvassers(PaginationQueryFilter pagination, CanvasserQueryFilter filter);
    Task<ResponsePost> InsertCanvasser(CanvasserDto dto);
    Task<ResponsePost> UpdateCanvasser(long id, CanvasserDto dto);
    Task<ResponsePost> DeleteCanvasser(long id);
}
