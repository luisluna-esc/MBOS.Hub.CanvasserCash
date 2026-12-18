using CanvasserCash.Application.Dtos.Campaigns;
using CanvasserCash.core.Entities.ResponseApi.DisplayFormat;
using CanvasserCash.core.QueryFilters.Campaigns;
using CanvasserCash.core.QueryFilters.Pagination;

namespace CanvasserCash.Application.Interfaces.Campaigns;

public interface ITeamService
{
    Task<ResponseGetObject> GetAllTeams(PaginationQueryFilter pagination, TeamQueryFilter filter);
    Task<ResponsePost> InsertTeam(TeamDto dto);
    Task<ResponsePost> UpdateTeam(long id, TeamDto dto);
    Task<ResponsePost> DeleteTeam(long id);
}
