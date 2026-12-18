using CanvasserCash.Application.Dtos.Security;
using CanvasserCash.core.Entities.ResponseApi.DisplayFormat;
using CanvasserCash.core.QueryFilters.Pagination;
using CanvasserCash.core.QueryFilters.Security;

namespace CanvasserCash.Application.Interfaces.Security;

public interface IMenuService
{
    Task<ResponseGetObject> GetAllMenus(PaginationQueryFilter paginationQueryFilter, MenuQueryFilter menuQueryFilter);
    Task<ResponsePost> InsertMenu(MenuDto menuDto);
    Task<ResponsePost> UpdateMenu(long id, MenuDto menuDto);
    Task<ResponsePost> DeleteMenu(long id);
    Task<ResponseGetObject> GetMyMenu();
}