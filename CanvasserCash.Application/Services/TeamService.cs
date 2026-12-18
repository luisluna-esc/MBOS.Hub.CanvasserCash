using CanvasserCash.Application.Dtos.Campaigns;
using CanvasserCash.Application.Interfaces.Campaigns;
using CanvasserCash.core.Configuration;
using CanvasserCash.core.Entities.Campaigns;
using CanvasserCash.core.Entities.ResponseApi.Details;
using CanvasserCash.core.Entities.ResponseApi.DisplayFormat;
using CanvasserCash.core.Entities.Security;
using CanvasserCash.core.Interfaces;
using CanvasserCash.core.QueryFilters.Campaigns;
using CanvasserCash.core.QueryFilters.Pagination;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace CanvasserCash.Application.Services;

public class TeamService : ITeamService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly PaginationOptions _paginationOptions;
    private readonly IValidator<TeamDto> _validator;
    private readonly ITeamScopeService _scope;

    public TeamService(IUnitOfWork unitOfWork, PaginationOptions paginationOptions, IValidator<TeamDto> validator, ITeamScopeService scope)
    {
        _unitOfWork = unitOfWork;
        _paginationOptions = paginationOptions;
        _validator = validator;
        _scope = scope;
    }

    public async Task<ResponseGetObject> GetAllTeams(PaginationQueryFilter pagination, TeamQueryFilter filter)
    {
        var (pageNumber, pageSize) = ServiceResponses.Page(pagination.PageNumber, pagination.PageSize, _paginationOptions);
        var query = _unitOfWork.Repository<Team>().Query();

        var allowed = await _scope.GetAllowedTeamIdsAsync();
        if (allowed is not null)
        {
            query = query.Where(t => allowed.Contains(t.TeamId));
        }

        if (filter.CampaignId.HasValue) query = query.Where(t => t.CampaignId == filter.CampaignId.Value);
        if (filter.LeaderUserId.HasValue)
        {
            var leaderId = filter.LeaderUserId.Value;
            query = query.Where(t => _unitOfWork.Repository<TeamLeader>().Query().Any(l => l.TeamId == t.TeamId && l.AppUserId == leaderId));
        }
        if (filter.IsActive.HasValue) query = query.Where(t => t.IsActive == filter.IsActive.Value);
        if (!string.IsNullOrWhiteSpace(pagination.SearchCriteria))
        {
            var search = pagination.SearchCriteria.Trim().ToLower();
            query = query.Where(t => t.Name.ToLower().Contains(search));
        }

        var total = await query.CountAsync();
        var rows = await (
            from t in query
            join c in _unitOfWork.Repository<Campaign>().Query() on t.CampaignId equals c.CampaignId
            orderby c.StartDate descending, t.Name
            select new TeamDto
            {
                TeamId = t.TeamId,
                CampaignId = t.CampaignId,
                Name = t.Name,
                IsActive = t.IsActive,
                CampaignName = c.Name,
                CanvasserCount = _unitOfWork.Repository<Canvasser>().Query().Count(x => x.TeamId == t.TeamId && x.IsActive)
            })
            .Skip((pageNumber - 1) * pageSize).Take(pageSize)
            .ToListAsync();

        // Líderes de los equipos de esta página (un equipo puede tener varios).
        var teamIds = rows.Select(r => r.TeamId).ToList();
        var leaders = await (
            from l in _unitOfWork.Repository<TeamLeader>().Query()
            join u in _unitOfWork.Repository<AppUser>().Query() on l.AppUserId equals u.AppUserId
            where teamIds.Contains(l.TeamId)
            orderby u.FirstName, u.LastName
            select new { l.TeamId, u.AppUserId, Name = u.FirstName + " " + u.LastName }).ToListAsync();
        foreach (var row in rows)
        {
            var own = leaders.Where(l => l.TeamId == row.TeamId).ToList();
            row.LeaderUserIds = own.Select(l => l.AppUserId).ToList();
            row.LeaderNames = own.Count == 0 ? null : string.Join(", ", own.Select(l => l.Name));
        }

        return ServiceResponses.Ok(new PagedResult<TeamDto>
        {
            Items = rows,
            TotalRecords = total,
            PageNumber = pageNumber,
            PageSize = pageSize
        });
    }

    public async Task<ResponsePost> InsertTeam(TeamDto dto)
    {
        var errors = await Validate(dto, 0);
        if (errors.Count > 0)
        {
            return ServiceResponses.BadRequest(0, errors);
        }

        return await _unitOfWork.InTransactionAsync(async () =>
        {
            var team = new Team
            {
                CampaignId = dto.CampaignId,
                Name = dto.Name.Trim(),
                IsActive = dto.IsActive
            };
            await _unitOfWork.Repository<Team>().AddAsync(team);
            await _unitOfWork.SaveChangesAsync();
            await SetLeaders(team.TeamId, dto.LeaderUserIds);

            return ServiceResponses.Created(team.TeamId, "Equipo creado correctamente.");
        });
    }

    public async Task<ResponsePost> UpdateTeam(long id, TeamDto dto)
    {
        var errors = await Validate(dto, id);
        if (errors.Count > 0)
        {
            return ServiceResponses.BadRequest(id, errors);
        }

        var repository = _unitOfWork.Repository<Team>();
        var team = await repository.GetByIdAsync(id);
        if (team is null)
        {
            return ServiceResponses.NotFound(id, "Equipo no encontrado.");
        }

        if (team.CampaignId != dto.CampaignId &&
            await _unitOfWork.Repository<Canvasser>().Query().AnyAsync(c => c.TeamId == id))
        {
            return ServiceResponses.BadRequest(id, "No se puede cambiar de campaña un equipo que ya tiene colportores.");
        }

        return await _unitOfWork.InTransactionAsync(async () =>
        {
            team.CampaignId = dto.CampaignId;
            team.Name = dto.Name.Trim();
            team.IsActive = dto.IsActive;
            repository.Update(team);
            await SetLeaders(id, dto.LeaderUserIds);

            return ServiceResponses.Success(id, "Equipo actualizado correctamente.");
        });
    }

    public async Task<ResponsePost> DeleteTeam(long id)
    {
        var repository = _unitOfWork.Repository<Team>();
        var team = await repository.GetByIdAsync(id);
        if (team is null)
        {
            return ServiceResponses.NotFound(id, "Equipo no encontrado.");
        }

        if (await _unitOfWork.Repository<Canvasser>().Query().AnyAsync(c => c.TeamId == id))
        {
            return ServiceResponses.BadRequest(id, "El equipo tiene colportores. Desactívelo en lugar de eliminarlo.");
        }

        repository.Remove(team);
        await _unitOfWork.SaveChangesAsync();
        return ServiceResponses.Success(id, "Equipo eliminado correctamente.");
    }

    /// <summary>Deja exactamente esos líderes en el equipo (agrega los nuevos y quita los que ya no están).</summary>
    private async Task SetLeaders(long teamId, IEnumerable<long> leaderUserIds)
    {
        var wanted = leaderUserIds.Distinct().ToHashSet();
        var repository = _unitOfWork.Repository<TeamLeader>();
        var current = await repository.Query().Where(l => l.TeamId == teamId).ToListAsync();

        foreach (var leader in current.Where(l => !wanted.Contains(l.AppUserId)))
        {
            repository.Remove(leader);
        }
        foreach (var userId in wanted.Where(u => current.All(l => l.AppUserId != u)))
        {
            await repository.AddAsync(new TeamLeader { TeamId = teamId, AppUserId = userId });
        }
        await _unitOfWork.SaveChangesAsync();
    }

    private async Task<List<Message>> Validate(TeamDto dto, long id)
    {
        var errors = (await _validator.ValidateAsync(dto)).ToMessages();
        if (errors.Count > 0) return errors;

        if (!await _unitOfWork.Repository<Campaign>().Query().AnyAsync(c => c.CampaignId == dto.CampaignId))
        {
            errors.Add(ServiceResponses.Error("La campaña no existe."));
        }

        var leaderIds = dto.LeaderUserIds.Distinct().ToList();
        if (leaderIds.Count > 0 &&
            await _unitOfWork.Repository<AppUser>().Query().CountAsync(u => leaderIds.Contains(u.AppUserId)) != leaderIds.Count)
        {
            errors.Add(ServiceResponses.Error("Uno de los usuarios líderes no existe."));
        }

        var name = dto.Name.Trim().ToLower();
        if (await _unitOfWork.Repository<Team>().Query()
                .AnyAsync(t => t.CampaignId == dto.CampaignId && t.TeamId != id && t.Name.ToLower() == name))
        {
            errors.Add(ServiceResponses.Error("Ya existe un equipo con ese nombre en la campaña."));
        }

        return errors;
    }
}
