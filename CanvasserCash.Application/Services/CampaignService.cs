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

public class CampaignService : ICampaignService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly PaginationOptions _paginationOptions;
    private readonly IValidator<CampaignDto> _validator;

    public CampaignService(IUnitOfWork unitOfWork, PaginationOptions paginationOptions, IValidator<CampaignDto> validator)
    {
        _unitOfWork = unitOfWork;
        _paginationOptions = paginationOptions;
        _validator = validator;
    }

    public async Task<ResponseGetObject> GetAllCampaigns(PaginationQueryFilter pagination, CampaignQueryFilter filter)
    {
        var (pageNumber, pageSize) = ServiceResponses.Page(pagination.PageNumber, pagination.PageSize, _paginationOptions);
        var query = _unitOfWork.Repository<Campaign>().Query();

        if (filter.IsActive.HasValue)
        {
            query = query.Where(c => c.IsActive == filter.IsActive.Value);
        }

        if (!string.IsNullOrWhiteSpace(pagination.SearchCriteria))
        {
            var search = pagination.SearchCriteria.Trim().ToLower();
            query = query.Where(c => c.Name.ToLower().Contains(search));
        }

        var total = await query.CountAsync();
        var items = await query
            .OrderByDescending(c => c.IsActive).ThenByDescending(c => c.StartDate)
            .Skip((pageNumber - 1) * pageSize).Take(pageSize)
            .ToListAsync();

        return ServiceResponses.Ok(new PagedResult<CampaignDto>
        {
            Items = items.Select(ToDto),
            TotalRecords = total,
            PageNumber = pageNumber,
            PageSize = pageSize
        });
    }

    public async Task<ResponseGetObject> GetCampaign(long id)
    {
        var campaign = await _unitOfWork.Repository<Campaign>().GetByIdAsync(id);
        return campaign is null
            ? ServiceResponses.GetNotFound("Campaña no encontrada.")
            : ServiceResponses.Ok(ToDto(campaign));
    }

    public async Task<ResponsePost> InsertCampaign(CampaignDto dto)
    {
        var errors = (await _validator.ValidateAsync(dto)).ToMessages();
        if (errors.Count > 0)
        {
            return ServiceResponses.BadRequest(0, errors);
        }

        var campaign = new Campaign();
        Apply(campaign, dto);
        await _unitOfWork.Repository<Campaign>().AddAsync(campaign);
        await _unitOfWork.SaveChangesAsync();

        return ServiceResponses.Created(campaign.CampaignId, "Campaña creada correctamente.");
    }

    public async Task<ResponsePost> UpdateCampaign(long id, CampaignDto dto)
    {
        var errors = (await _validator.ValidateAsync(dto)).ToMessages();
        if (errors.Count > 0)
        {
            return ServiceResponses.BadRequest(id, errors);
        }

        var repository = _unitOfWork.Repository<Campaign>();
        var campaign = await repository.GetByIdAsync(id);
        if (campaign is null)
        {
            return ServiceResponses.NotFound(id, "Campaña no encontrada.");
        }

        var valuesChanged = campaign.HourValue != dto.HourValue || campaign.PresentationValue != dto.PresentationValue
            || campaign.BookValue != dto.BookValue || campaign.BonusValue != dto.BonusValue;

        await _unitOfWork.InTransactionAsync(async () =>
        {
            Apply(campaign, dto);
            repository.Update(campaign);

            // Si cambian los valores de la tabla, se recalculan los billetes de todos los
            // reportes de la campaña (igual que el Excel, que siempre usa los valores actuales).
            if (valuesChanged)
            {
                var reports = await (from r in _unitOfWork.Repository<DailyReport>().Query()
                                     join c in _unitOfWork.Repository<Canvasser>().Query() on r.CanvasserId equals c.CanvasserId
                                     join t in _unitOfWork.Repository<Team>().Query() on c.TeamId equals t.TeamId
                                     where t.CampaignId == id
                                     select r).ToListAsync();
                // Query() es AsNoTracking: hay que marcar cada reporte con Update para que se guarde.
                var reportRepository = _unitOfWork.Repository<DailyReport>();
                foreach (var report in reports)
                {
                    report.EarnedCash = DailyReportService.Calculate(campaign, report.Hours, report.Presentations, report.Books, report.HasBonus);
                    reportRepository.Update(report);
                }
            }

            await _unitOfWork.SaveChangesAsync();
            return true;
        });

        return ServiceResponses.Success(id, valuesChanged
            ? "Campaña actualizada. Se recalcularon los billetes de sus reportes."
            : "Campaña actualizada correctamente.");
    }

    public async Task<ResponsePost> DeleteCampaign(long id)
    {
        var repository = _unitOfWork.Repository<Campaign>();
        var campaign = await repository.GetByIdAsync(id);
        if (campaign is null)
        {
            return ServiceResponses.NotFound(id, "Campaña no encontrada.");
        }

        if (await _unitOfWork.Repository<Team>().Query().AnyAsync(t => t.CampaignId == id) ||
            await _unitOfWork.Repository<Prize>().Query().AnyAsync(p => p.CampaignId == id))
        {
            return ServiceResponses.BadRequest(id, "La campaña tiene equipos o premios. Desactívela en lugar de eliminarla.");
        }

        repository.Remove(campaign);
        await _unitOfWork.SaveChangesAsync();
        return ServiceResponses.Success(id, "Campaña eliminada correctamente.");
    }

    private static void Apply(Campaign campaign, CampaignDto dto)
    {
        campaign.Name = dto.Name.Trim();
        campaign.StartDate = dto.StartDate;
        campaign.EndDate = dto.EndDate;
        campaign.HourValue = dto.HourValue;
        campaign.PresentationValue = dto.PresentationValue;
        campaign.BookValue = dto.BookValue;
        campaign.BonusValue = dto.BonusValue;
        campaign.BonusGoal = string.IsNullOrWhiteSpace(dto.BonusGoal) ? null : dto.BonusGoal.Trim();
        campaign.IsActive = dto.IsActive;
    }

    internal static CampaignDto ToDto(Campaign c) => new()
    {
        CampaignId = c.CampaignId,
        Name = c.Name,
        StartDate = c.StartDate,
        EndDate = c.EndDate,
        HourValue = c.HourValue,
        PresentationValue = c.PresentationValue,
        BookValue = c.BookValue,
        BonusValue = c.BonusValue,
        BonusGoal = c.BonusGoal,
        IsActive = c.IsActive
    };
}
