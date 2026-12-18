using CanvasserCash.Application.Dtos.Campaigns;
using CanvasserCash.Application.Interfaces.Campaigns;
using CanvasserCash.Application.Interfaces.Security;
using CanvasserCash.core.Configuration;
using CanvasserCash.core.Entities.Campaigns;
using CanvasserCash.core.Entities.ResponseApi.DisplayFormat;
using CanvasserCash.core.Interfaces;
using CanvasserCash.core.QueryFilters.Campaigns;
using CanvasserCash.core.QueryFilters.Pagination;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace CanvasserCash.Application.Services;

public class RedemptionService : IRedemptionService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly PaginationOptions _paginationOptions;
    private readonly IValidator<RedemptionDto> _validator;
    private readonly ITeamScopeService _scope;
    private readonly ICurrentUserService _currentUser;

    public RedemptionService(IUnitOfWork unitOfWork, PaginationOptions paginationOptions, IValidator<RedemptionDto> validator,
        ITeamScopeService scope, ICurrentUserService currentUser)
    {
        _unitOfWork = unitOfWork;
        _paginationOptions = paginationOptions;
        _validator = validator;
        _scope = scope;
        _currentUser = currentUser;
    }

    public async Task<ResponseGetObject> GetAllRedemptions(PaginationQueryFilter pagination, RedemptionQueryFilter filter)
    {
        var (pageNumber, pageSize) = ServiceResponses.Page(pagination.PageNumber, pagination.PageSize, _paginationOptions);

        var query =
            from r in _unitOfWork.Repository<Redemption>().Query()
            join c in _unitOfWork.Repository<Canvasser>().Query() on r.CanvasserId equals c.CanvasserId
            join t in _unitOfWork.Repository<Team>().Query() on c.TeamId equals t.TeamId
            join p in _unitOfWork.Repository<Prize>().Query() on r.PrizeId equals p.PrizeId
            select new { r, c, t, p };

        var allowed = await _scope.GetAllowedTeamIdsAsync();
        if (allowed is not null) query = query.Where(x => allowed.Contains(x.t.TeamId));
        if (filter.CampaignId.HasValue) query = query.Where(x => x.t.CampaignId == filter.CampaignId.Value);
        if (filter.TeamId.HasValue) query = query.Where(x => x.t.TeamId == filter.TeamId.Value);
        if (filter.CanvasserId.HasValue) query = query.Where(x => x.c.CanvasserId == filter.CanvasserId.Value);
        if (filter.PrizeId.HasValue) query = query.Where(x => x.p.PrizeId == filter.PrizeId.Value);
        if (filter.DateFrom.HasValue) query = query.Where(x => x.r.RedemptionDate >= filter.DateFrom.Value);
        if (filter.DateTo.HasValue) query = query.Where(x => x.r.RedemptionDate <= filter.DateTo.Value);
        if (!string.IsNullOrWhiteSpace(pagination.SearchCriteria))
        {
            var search = pagination.SearchCriteria.Trim().ToLower();
            query = query.Where(x => x.c.FullName.ToLower().Contains(search) || x.p.Name.ToLower().Contains(search));
        }

        var total = await query.CountAsync();
        var rows = await query
            .OrderByDescending(x => x.r.RedemptionDate).ThenByDescending(x => x.r.RedemptionId)
            .Skip((pageNumber - 1) * pageSize).Take(pageSize)
            .Select(x => new RedemptionDto
            {
                RedemptionId = x.r.RedemptionId,
                CanvasserId = x.r.CanvasserId,
                PrizeId = x.r.PrizeId,
                Quantity = x.r.Quantity,
                RedemptionDate = x.r.RedemptionDate,
                Notes = x.r.Notes,
                UnitPrice = x.r.UnitPrice,
                Total = x.r.Total,
                CanvasserName = x.c.FullName,
                TeamName = x.t.Name,
                PrizeName = x.p.Name
            })
            .ToListAsync();

        return ServiceResponses.Ok(new PagedResult<RedemptionDto>
        {
            Items = rows,
            TotalRecords = total,
            PageNumber = pageNumber,
            PageSize = pageSize
        });
    }

    public async Task<ResponsePost> InsertRedemption(RedemptionDto dto)
    {
        var errors = (await _validator.ValidateAsync(dto)).ToMessages();
        if (errors.Count > 0) return ServiceResponses.BadRequest(0, errors);

        var canvasser = await (
            from c in _unitOfWork.Repository<Canvasser>().Query()
            join t in _unitOfWork.Repository<Team>().Query() on c.TeamId equals t.TeamId
            where c.CanvasserId == dto.CanvasserId
            select new { c.CanvasserId, c.IsActive, t.TeamId, t.CampaignId }).FirstOrDefaultAsync();
        if (canvasser is null) return ServiceResponses.BadRequest(0, "El colportor no existe.");
        if (!await _scope.CanUseTeamAsync(canvasser.TeamId)) return ServiceResponses.Forbidden(0);

        var prizeRepository = _unitOfWork.Repository<Prize>();
        var prize = await prizeRepository.GetByIdAsync(dto.PrizeId);
        if (prize is null || !prize.IsActive) return ServiceResponses.BadRequest(0, "El premio no existe o no está disponible.");
        if (prize.CampaignId != canvasser.CampaignId)
        {
            return ServiceResponses.BadRequest(0, "El premio no pertenece a la campaña del colportor.");
        }
        if (prize.Stock.HasValue && prize.Stock.Value < dto.Quantity)
        {
            return ServiceResponses.BadRequest(0, $"Solo quedan {prize.Stock.Value} unidades de este premio.");
        }

        var total = prize.Price * dto.Quantity;

        return await _unitOfWork.InTransactionAsync(async () =>
        {
            var balance = await GetBalance(dto.CanvasserId);
            if (total > balance)
            {
                return ServiceResponses.BadRequest(0,
                    $"Saldo insuficiente: el colportor tiene {balance:0.##} ColporCash y el canje cuesta {total:0.##}.");
            }

            var redemption = new Redemption
            {
                CanvasserId = dto.CanvasserId,
                PrizeId = dto.PrizeId,
                Quantity = dto.Quantity,
                UnitPrice = prize.Price,
                Total = total,
                RedemptionDate = dto.RedemptionDate,
                Notes = string.IsNullOrWhiteSpace(dto.Notes) ? null : dto.Notes.Trim(),
                CreatedById = _currentUser.AppUserId
            };
            await _unitOfWork.Repository<Redemption>().AddAsync(redemption);

            if (prize.Stock.HasValue)
            {
                prize.Stock -= dto.Quantity;
                prizeRepository.Update(prize);
            }

            await _unitOfWork.SaveChangesAsync();
            return ServiceResponses.Created(redemption.RedemptionId,
                $"Canje registrado. Saldo restante: {balance - total:0.##} ColporCash.");
        });
    }

    public async Task<ResponsePost> DeleteRedemption(long id)
    {
        var repository = _unitOfWork.Repository<Redemption>();
        var redemption = await repository.GetByIdAsync(id);
        if (redemption is null) return ServiceResponses.NotFound(id, "Canje no encontrado.");

        var teamId = await _unitOfWork.Repository<Canvasser>().Query()
            .Where(c => c.CanvasserId == redemption.CanvasserId).Select(c => c.TeamId).FirstOrDefaultAsync();
        if (!await _scope.CanUseTeamAsync(teamId)) return ServiceResponses.Forbidden(id);

        return await _unitOfWork.InTransactionAsync(async () =>
        {
            // Anular el canje devuelve las unidades al premio (si lleva control de cantidad).
            var prizeRepository = _unitOfWork.Repository<Prize>();
            var prize = await prizeRepository.GetByIdAsync(redemption.PrizeId);
            if (prize?.Stock is not null)
            {
                prize.Stock += redemption.Quantity;
                prizeRepository.Update(prize);
            }

            repository.Remove(redemption);
            await _unitOfWork.SaveChangesAsync();
            return ServiceResponses.Success(id, "Canje anulado. Los ColporCash volvieron al saldo del colportor.");
        });
    }

    private async Task<decimal> GetBalance(long canvasserId)
    {
        var earned = await _unitOfWork.Repository<DailyReport>().Query()
            .Where(r => r.CanvasserId == canvasserId).SumAsync(r => (decimal?)r.EarnedCash) ?? 0;
        var redeemed = await _unitOfWork.Repository<Redemption>().Query()
            .Where(r => r.CanvasserId == canvasserId).SumAsync(r => (decimal?)r.Total) ?? 0;
        return earned - redeemed;
    }
}
