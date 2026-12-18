using CanvasserCash.Application.Dtos.Campaigns;
using CanvasserCash.Application.Interfaces.Campaigns;
using CanvasserCash.core.Configuration;
using CanvasserCash.core.Entities.Campaigns;
using CanvasserCash.core.Entities.ResponseApi.DisplayFormat;
using CanvasserCash.core.Interfaces;
using CanvasserCash.core.QueryFilters.Campaigns;
using CanvasserCash.core.QueryFilters.Pagination;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace CanvasserCash.Application.Services;

public class PrizeService : IPrizeService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly PaginationOptions _paginationOptions;
    private readonly IValidator<PrizeDto> _validator;

    public PrizeService(IUnitOfWork unitOfWork, PaginationOptions paginationOptions, IValidator<PrizeDto> validator)
    {
        _unitOfWork = unitOfWork;
        _paginationOptions = paginationOptions;
        _validator = validator;
    }

    public async Task<ResponseGetObject> GetAllPrizes(PaginationQueryFilter pagination, PrizeQueryFilter filter)
    {
        var (pageNumber, pageSize) = ServiceResponses.Page(pagination.PageNumber, pagination.PageSize, _paginationOptions);
        var query = _unitOfWork.Repository<Prize>().Query();

        if (filter.CampaignId.HasValue) query = query.Where(p => p.CampaignId == filter.CampaignId.Value);
        if (filter.IsActive.HasValue) query = query.Where(p => p.IsActive == filter.IsActive.Value);
        if (!string.IsNullOrWhiteSpace(pagination.SearchCriteria))
        {
            var search = pagination.SearchCriteria.Trim().ToLower();
            query = query.Where(p => p.Name.ToLower().Contains(search));
        }

        var total = await query.CountAsync();
        var items = await query.OrderBy(p => p.Price).ThenBy(p => p.Name)
            .Skip((pageNumber - 1) * pageSize).Take(pageSize).ToListAsync();

        return ServiceResponses.Ok(new PagedResult<PrizeDto>
        {
            Items = items.Select(p => new PrizeDto
            {
                PrizeId = p.PrizeId,
                CampaignId = p.CampaignId,
                Name = p.Name,
                Description = p.Description,
                Price = p.Price,
                Stock = p.Stock,
                IsActive = p.IsActive
            }),
            TotalRecords = total,
            PageNumber = pageNumber,
            PageSize = pageSize
        });
    }

    public async Task<ResponsePost> InsertPrize(PrizeDto dto)
    {
        var errors = (await _validator.ValidateAsync(dto)).ToMessages();
        if (errors.Count == 0 && !await _unitOfWork.Repository<Campaign>().Query().AnyAsync(c => c.CampaignId == dto.CampaignId))
        {
            errors.Add(ServiceResponses.Error("La campaña no existe."));
        }
        if (errors.Count > 0) return ServiceResponses.BadRequest(0, errors);

        var prize = new Prize();
        Apply(prize, dto);
        await _unitOfWork.Repository<Prize>().AddAsync(prize);
        await _unitOfWork.SaveChangesAsync();
        return ServiceResponses.Created(prize.PrizeId, "Premio creado correctamente.");
    }

    public async Task<ResponsePost> UpdatePrize(long id, PrizeDto dto)
    {
        var errors = (await _validator.ValidateAsync(dto)).ToMessages();
        if (errors.Count > 0) return ServiceResponses.BadRequest(id, errors);

        var repository = _unitOfWork.Repository<Prize>();
        var prize = await repository.GetByIdAsync(id);
        if (prize is null) return ServiceResponses.NotFound(id, "Premio no encontrado.");
        if (prize.CampaignId != dto.CampaignId &&
            await _unitOfWork.Repository<Redemption>().Query().AnyAsync(r => r.PrizeId == id))
        {
            return ServiceResponses.BadRequest(id, "No se puede cambiar de campaña un premio que ya fue canjeado.");
        }

        Apply(prize, dto);
        repository.Update(prize);
        await _unitOfWork.SaveChangesAsync();
        return ServiceResponses.Success(id, "Premio actualizado correctamente.");
    }

    public async Task<ResponsePost> DeletePrize(long id)
    {
        var repository = _unitOfWork.Repository<Prize>();
        var prize = await repository.GetByIdAsync(id);
        if (prize is null) return ServiceResponses.NotFound(id, "Premio no encontrado.");
        if (await _unitOfWork.Repository<Redemption>().Query().AnyAsync(r => r.PrizeId == id))
        {
            return ServiceResponses.BadRequest(id, "El premio ya fue canjeado. Desactívelo en lugar de eliminarlo.");
        }

        repository.Remove(prize);
        await _unitOfWork.SaveChangesAsync();
        return ServiceResponses.Success(id, "Premio eliminado correctamente.");
    }

    private static void Apply(Prize prize, PrizeDto dto)
    {
        prize.CampaignId = dto.CampaignId;
        prize.Name = dto.Name.Trim();
        prize.Description = string.IsNullOrWhiteSpace(dto.Description) ? null : dto.Description.Trim();
        prize.Price = dto.Price;
        prize.Stock = dto.Stock;
        prize.IsActive = dto.IsActive;
    }
}
