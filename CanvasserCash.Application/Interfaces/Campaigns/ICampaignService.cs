using CanvasserCash.Application.Dtos.Campaigns;
using CanvasserCash.core.Entities.ResponseApi.DisplayFormat;
using CanvasserCash.core.QueryFilters.Campaigns;
using CanvasserCash.core.QueryFilters.Pagination;

namespace CanvasserCash.Application.Interfaces.Campaigns;

public interface ICampaignService
{
    Task<ResponseGetObject> GetAllCampaigns(PaginationQueryFilter pagination, CampaignQueryFilter filter);
    Task<ResponseGetObject> GetCampaign(long id);
    Task<ResponsePost> InsertCampaign(CampaignDto dto);
    Task<ResponsePost> UpdateCampaign(long id, CampaignDto dto);
    Task<ResponsePost> DeleteCampaign(long id);
}
