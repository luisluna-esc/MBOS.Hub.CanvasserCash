using CanvasserCash.Application.Dtos.Campaigns;
using CanvasserCash.core.Entities.ResponseApi.DisplayFormat;
using CanvasserCash.core.QueryFilters.Campaigns;
using CanvasserCash.core.QueryFilters.Pagination;

namespace CanvasserCash.Application.Interfaces.Campaigns;

/// <summary>Cuenta individual, ranking por equipos, dashboard y su exportación a Excel.</summary>
public interface IAccountService
{
    Task<ResponseGetObject> GetAccounts(PaginationQueryFilter pagination, AccountQueryFilter filter);
    Task<ResponseGetObject> GetAccountDetail(long canvasserId);
    Task<ResponseGetObject> GetTeamRanking(AccountQueryFilter filter);
    Task<ResponseGetObject> GetDashboard(AccountQueryFilter filter);
    Task<List<CanvasserAccountDto>> BuildAccounts(AccountQueryFilter filter, string? search = null);
    Task<List<TeamRankingDto>> BuildTeamRanking(AccountQueryFilter filter);
    Task<byte[]> ExportAccountsExcel(AccountQueryFilter filter);
    Task<byte[]> ExportRankingExcel(AccountQueryFilter filter);
}
