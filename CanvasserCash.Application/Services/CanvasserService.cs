using CanvasserCash.Application.Dtos.Campaigns;
using CanvasserCash.Application.Interfaces.Campaigns;
using CanvasserCash.core.Configuration;
using CanvasserCash.core.Entities.Campaigns;
using CanvasserCash.core.Entities.ResponseApi.Details;
using CanvasserCash.core.Entities.ResponseApi.DisplayFormat;
using CanvasserCash.core.Interfaces;
using CanvasserCash.core.QueryFilters.Campaigns;
using CanvasserCash.core.QueryFilters.Pagination;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace CanvasserCash.Application.Services;

public class CanvasserService : ICanvasserService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly PaginationOptions _paginationOptions;
    private readonly IValidator<CanvasserDto> _validator;
    private readonly ITeamScopeService _scope;

    public CanvasserService(IUnitOfWork unitOfWork, PaginationOptions paginationOptions, IValidator<CanvasserDto> validator, ITeamScopeService scope)
    {
        _unitOfWork = unitOfWork;
        _paginationOptions = paginationOptions;
        _validator = validator;
        _scope = scope;
    }

    public async Task<ResponseGetObject> GetAllCanvassers(PaginationQueryFilter pagination, CanvasserQueryFilter filter)
    {
        var (pageNumber, pageSize) = ServiceResponses.Page(pagination.PageNumber, pagination.PageSize, _paginationOptions);

        var query =
            from c in _unitOfWork.Repository<Canvasser>().Query()
            join t in _unitOfWork.Repository<Team>().Query() on c.TeamId equals t.TeamId
            select new { c, t };

        var allowed = await _scope.GetAllowedTeamIdsAsync();
        if (allowed is not null) query = query.Where(x => allowed.Contains(x.t.TeamId));
        if (filter.CampaignId.HasValue) query = query.Where(x => x.t.CampaignId == filter.CampaignId.Value);
        if (filter.TeamId.HasValue) query = query.Where(x => x.c.TeamId == filter.TeamId.Value);
        if (filter.IsActive.HasValue) query = query.Where(x => x.c.IsActive == filter.IsActive.Value);
        if (!string.IsNullOrWhiteSpace(pagination.SearchCriteria))
        {
            var search = pagination.SearchCriteria.Trim().ToLower();
            query = query.Where(x => x.c.FullName.ToLower().Contains(search) ||
                                     (x.c.DocumentNumber != null && x.c.DocumentNumber.ToLower().Contains(search)));
        }

        var total = await query.CountAsync();
        var rows = await query
            .OrderBy(x => x.t.Name).ThenBy(x => x.c.FullName)
            .Skip((pageNumber - 1) * pageSize).Take(pageSize)
            .Select(x => new CanvasserDto
            {
                CanvasserId = x.c.CanvasserId,
                TeamId = x.c.TeamId,
                FullName = x.c.FullName,
                DocumentNumber = x.c.DocumentNumber,
                Phone = x.c.Phone,
                IsActive = x.c.IsActive,
                TeamName = x.t.Name,
                CampaignId = x.t.CampaignId
            })
            .ToListAsync();

        return ServiceResponses.Ok(new PagedResult<CanvasserDto>
        {
            Items = rows,
            TotalRecords = total,
            PageNumber = pageNumber,
            PageSize = pageSize
        });
    }

    public async Task<ResponsePost> InsertCanvasser(CanvasserDto dto)
    {
        if (!await _scope.CanUseTeamAsync(dto.TeamId)) return ServiceResponses.Forbidden(0);

        var errors = await Validate(dto, 0);
        if (errors.Count > 0) return ServiceResponses.BadRequest(0, errors);

        var canvasser = new Canvasser();
        Apply(canvasser, dto);
        await _unitOfWork.Repository<Canvasser>().AddAsync(canvasser);
        await _unitOfWork.SaveChangesAsync();

        return ServiceResponses.Created(canvasser.CanvasserId, "Colportor registrado correctamente.");
    }

    public async Task<ResponsePost> UpdateCanvasser(long id, CanvasserDto dto)
    {
        var repository = _unitOfWork.Repository<Canvasser>();
        var canvasser = await repository.GetByIdAsync(id);
        if (canvasser is null) return ServiceResponses.NotFound(id, "Colportor no encontrado.");
        if (!await _scope.CanUseTeamAsync(canvasser.TeamId) || !await _scope.CanUseTeamAsync(dto.TeamId))
        {
            return ServiceResponses.Forbidden(id);
        }

        var errors = await Validate(dto, id);
        if (canvasser.TeamId != dto.TeamId)
        {
            // Solo se puede mover a otro equipo de la misma campaña: sus billetes son de esa campaña.
            var campaigns = await _unitOfWork.Repository<Team>().Query()
                .Where(t => t.TeamId == canvasser.TeamId || t.TeamId == dto.TeamId)
                .Select(t => t.CampaignId).Distinct().CountAsync();
            if (campaigns > 1)
            {
                errors.Add(ServiceResponses.Error("Solo se puede cambiar a un equipo de la misma campaña."));
            }
        }
        if (errors.Count > 0) return ServiceResponses.BadRequest(id, errors);

        Apply(canvasser, dto);
        repository.Update(canvasser);
        await _unitOfWork.SaveChangesAsync();

        return ServiceResponses.Success(id, "Colportor actualizado correctamente.");
    }

    public async Task<ResponsePost> DeleteCanvasser(long id)
    {
        var repository = _unitOfWork.Repository<Canvasser>();
        var canvasser = await repository.GetByIdAsync(id);
        if (canvasser is null) return ServiceResponses.NotFound(id, "Colportor no encontrado.");
        if (!await _scope.CanUseTeamAsync(canvasser.TeamId)) return ServiceResponses.Forbidden(id);

        if (await _unitOfWork.Repository<DailyReport>().Query().AnyAsync(r => r.CanvasserId == id) ||
            await _unitOfWork.Repository<Redemption>().Query().AnyAsync(r => r.CanvasserId == id))
        {
            return ServiceResponses.BadRequest(id, "El colportor tiene reportes o canjes. Desactívelo en lugar de eliminarlo.");
        }

        repository.Remove(canvasser);
        await _unitOfWork.SaveChangesAsync();
        return ServiceResponses.Success(id, "Colportor eliminado correctamente.");
    }

    private async Task<List<Message>> Validate(CanvasserDto dto, long id)
    {
        var errors = (await _validator.ValidateAsync(dto)).ToMessages();
        if (errors.Count > 0) return errors;

        if (!await _unitOfWork.Repository<Team>().Query().AnyAsync(t => t.TeamId == dto.TeamId))
        {
            errors.Add(ServiceResponses.Error("El equipo no existe."));
            return errors;
        }

        var name = dto.FullName.Trim().ToLower();
        var duplicated = await (
            from c in _unitOfWork.Repository<Canvasser>().Query()
            join t in _unitOfWork.Repository<Team>().Query() on c.TeamId equals t.TeamId
            where c.CanvasserId != id && c.FullName.ToLower() == name
                  && t.CampaignId == _unitOfWork.Repository<Team>().Query().Where(x => x.TeamId == dto.TeamId).Select(x => x.CampaignId).First()
            select c).AnyAsync();
        if (duplicated)
        {
            errors.Add(ServiceResponses.Error("Ya existe un colportor con ese nombre en la campaña."));
        }

        return errors;
    }

    private static void Apply(Canvasser canvasser, CanvasserDto dto)
    {
        canvasser.TeamId = dto.TeamId;
        canvasser.FullName = dto.FullName.Trim();
        canvasser.DocumentNumber = string.IsNullOrWhiteSpace(dto.DocumentNumber) ? null : dto.DocumentNumber.Trim();
        canvasser.Phone = string.IsNullOrWhiteSpace(dto.Phone) ? null : dto.Phone.Trim();
        canvasser.IsActive = dto.IsActive;
    }
}
