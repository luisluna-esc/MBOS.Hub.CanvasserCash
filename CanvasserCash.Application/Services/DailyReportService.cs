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

public class DailyReportService : IDailyReportService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly PaginationOptions _paginationOptions;
    private readonly IValidator<DailyReportDto> _validator;
    private readonly ITeamScopeService _scope;
    private readonly ICurrentUserService _currentUser;

    public DailyReportService(IUnitOfWork unitOfWork, PaginationOptions paginationOptions, IValidator<DailyReportDto> validator,
        ITeamScopeService scope, ICurrentUserService currentUser)
    {
        _unitOfWork = unitOfWork;
        _paginationOptions = paginationOptions;
        _validator = validator;
        _scope = scope;
        _currentUser = currentUser;
    }

    /// <summary>
    /// Fórmula de la hoja "Reportes Diarios":
    /// horas × valor hora + presentaciones × valor presentación + libros × valor libro + bono (si "Sí").
    /// </summary>
    public static decimal Calculate(Campaign campaign, decimal hours, int presentations, int books, bool hasBonus) =>
        hours * campaign.HourValue
        + presentations * campaign.PresentationValue
        + books * campaign.BookValue
        + (hasBonus ? campaign.BonusValue : 0);

    public async Task<ResponseGetObject> GetAllDailyReports(PaginationQueryFilter pagination, DailyReportQueryFilter filter)
    {
        var (pageNumber, pageSize) = ServiceResponses.Page(pagination.PageNumber, pagination.PageSize, _paginationOptions);

        var query =
            from r in _unitOfWork.Repository<DailyReport>().Query()
            join c in _unitOfWork.Repository<Canvasser>().Query() on r.CanvasserId equals c.CanvasserId
            join t in _unitOfWork.Repository<Team>().Query() on c.TeamId equals t.TeamId
            select new { r, c, t };

        var allowed = await _scope.GetAllowedTeamIdsAsync();
        if (allowed is not null) query = query.Where(x => allowed.Contains(x.t.TeamId));
        if (filter.CampaignId.HasValue) query = query.Where(x => x.t.CampaignId == filter.CampaignId.Value);
        if (filter.TeamId.HasValue) query = query.Where(x => x.t.TeamId == filter.TeamId.Value);
        if (filter.CanvasserId.HasValue) query = query.Where(x => x.c.CanvasserId == filter.CanvasserId.Value);
        if (filter.DateFrom.HasValue) query = query.Where(x => x.r.ReportDate >= filter.DateFrom.Value);
        if (filter.DateTo.HasValue) query = query.Where(x => x.r.ReportDate <= filter.DateTo.Value);
        if (!string.IsNullOrWhiteSpace(pagination.SearchCriteria))
        {
            var search = pagination.SearchCriteria.Trim().ToLower();
            query = query.Where(x => x.c.FullName.ToLower().Contains(search));
        }

        var total = await query.CountAsync();
        var rows = await query
            .OrderByDescending(x => x.r.ReportDate).ThenBy(x => x.t.Name).ThenBy(x => x.c.FullName)
            .Skip((pageNumber - 1) * pageSize).Take(pageSize)
            .Select(x => new DailyReportDto
            {
                DailyReportId = x.r.DailyReportId,
                CanvasserId = x.r.CanvasserId,
                ReportDate = x.r.ReportDate,
                Hours = x.r.Hours,
                Presentations = x.r.Presentations,
                Books = x.r.Books,
                HasBonus = x.r.HasBonus,
                Notes = x.r.Notes,
                EarnedCash = x.r.EarnedCash,
                CanvasserName = x.c.FullName,
                TeamId = x.t.TeamId,
                TeamName = x.t.Name
            })
            .ToListAsync();

        return ServiceResponses.Ok(new PagedResult<DailyReportDto>
        {
            Items = rows,
            TotalRecords = total,
            PageNumber = pageNumber,
            PageSize = pageSize
        });
    }

    public async Task<ResponsePost> InsertDailyReport(DailyReportDto dto) => await Save(0, dto);

    public async Task<ResponsePost> UpdateDailyReport(long id, DailyReportDto dto) => await Save(id, dto);

    public async Task<ResponsePost> DeleteDailyReport(long id)
    {
        var repository = _unitOfWork.Repository<DailyReport>();
        var report = await repository.GetByIdAsync(id);
        if (report is null) return ServiceResponses.NotFound(id, "Reporte no encontrado.");

        var teamId = await TeamOf(report.CanvasserId);
        if (!await _scope.CanUseTeamAsync(teamId)) return ServiceResponses.Forbidden(id);

        var shortfall = await ShortfallIfRemoved(report.CanvasserId, report.EarnedCash);
        if (shortfall is not null) return ServiceResponses.BadRequest(id, shortfall);

        repository.Remove(report);
        await _unitOfWork.SaveChangesAsync();
        return ServiceResponses.Success(id, "Reporte eliminado correctamente.");
    }

    private async Task<ResponsePost> Save(long id, DailyReportDto dto)
    {
        var errors = (await _validator.ValidateAsync(dto)).ToMessages();
        if (errors.Count > 0) return ServiceResponses.BadRequest(id, errors);

        var context = await (
            from c in _unitOfWork.Repository<Canvasser>().Query()
            join t in _unitOfWork.Repository<Team>().Query() on c.TeamId equals t.TeamId
            join k in _unitOfWork.Repository<Campaign>().Query() on t.CampaignId equals k.CampaignId
            where c.CanvasserId == dto.CanvasserId
            select new { Canvasser = c, Team = t, Campaign = k }).FirstOrDefaultAsync();

        if (context is null) return ServiceResponses.BadRequest(id, "El colportor no existe.");
        if (!await _scope.CanUseTeamAsync(context.Team.TeamId)) return ServiceResponses.Forbidden(id);
        if (!context.Campaign.IsActive) return ServiceResponses.BadRequest(id, "La campaña del colportor está cerrada.");
        if (dto.ReportDate < context.Campaign.StartDate ||
            (context.Campaign.EndDate.HasValue && dto.ReportDate > context.Campaign.EndDate.Value))
        {
            return ServiceResponses.BadRequest(id, "La fecha está fuera del periodo de la campaña.");
        }

        var repository = _unitOfWork.Repository<DailyReport>();
        if (await repository.Query().AnyAsync(r => r.DailyReportId != id && r.CanvasserId == dto.CanvasserId && r.ReportDate == dto.ReportDate))
        {
            return ServiceResponses.BadRequest(id, "El colportor ya tiene un reporte en esa fecha. Edite el existente.");
        }

        DailyReport? report;
        if (id == 0)
        {
            report = new DailyReport { CreatedById = _currentUser.AppUserId };
        }
        else
        {
            report = await repository.GetByIdAsync(id);
            if (report is null) return ServiceResponses.NotFound(id, "Reporte no encontrado.");
            if (report.CanvasserId != dto.CanvasserId && !await _scope.CanUseTeamAsync(await TeamOf(report.CanvasserId)))
            {
                return ServiceResponses.Forbidden(id);
            }

            // Lo que el dueño actual del reporte pierde con este cambio (todo, si el reporte pasa a otro colportor).
            var newEarned = Calculate(context.Campaign, dto.Hours, dto.Presentations, dto.Books, dto.HasBonus);
            var lost = report.CanvasserId == dto.CanvasserId ? report.EarnedCash - newEarned : report.EarnedCash;
            var shortfall = await ShortfallIfRemoved(report.CanvasserId, lost);
            if (shortfall is not null) return ServiceResponses.BadRequest(id, shortfall);
        }

        report.CanvasserId = dto.CanvasserId;
        report.ReportDate = dto.ReportDate;
        report.Hours = dto.Hours;
        report.Presentations = dto.Presentations;
        report.Books = dto.Books;
        report.HasBonus = dto.HasBonus;
        report.Notes = string.IsNullOrWhiteSpace(dto.Notes) ? null : dto.Notes.Trim();
        report.EarnedCash = Calculate(context.Campaign, dto.Hours, dto.Presentations, dto.Books, dto.HasBonus);

        if (id == 0)
        {
            await repository.AddAsync(report);
        }
        else
        {
            repository.Update(report);
        }
        await _unitOfWork.SaveChangesAsync();

        var message = $"Reporte guardado: {report.EarnedCash:0.##} ColporCash.";
        return id == 0 ? ServiceResponses.Created(report.DailyReportId, message) : ServiceResponses.Success(id, message);
    }

    /// <summary>
    /// Los billetes de un reporte pueden estar ya canjeados en la tienda. Si quitarle <paramref name="amount"/>
    /// al colportor dejaría su saldo negativo, devuelve el motivo del rechazo; si no, null.
    /// </summary>
    private async Task<string?> ShortfallIfRemoved(long canvasserId, decimal amount)
    {
        if (amount <= 0) return null;

        var earned = await _unitOfWork.Repository<DailyReport>().Query()
            .Where(r => r.CanvasserId == canvasserId).SumAsync(r => (decimal?)r.EarnedCash) ?? 0;
        var redeemed = await _unitOfWork.Repository<Redemption>().Query()
            .Where(r => r.CanvasserId == canvasserId).SumAsync(r => (decimal?)r.Total) ?? 0;
        var balance = earned - redeemed;

        return balance - amount < 0
            ? $"No se puede: el colportor ya canjeó esos billetes y su saldo quedaría en {balance - amount:0.##} ColporCash. Anule primero el canje."
            : null;
    }

    private Task<long> TeamOf(long canvasserId) =>
        _unitOfWork.Repository<Canvasser>().Query().Where(c => c.CanvasserId == canvasserId).Select(c => c.TeamId).FirstOrDefaultAsync();
}
