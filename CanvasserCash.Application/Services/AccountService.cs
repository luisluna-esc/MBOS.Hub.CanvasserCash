using CanvasserCash.Application.Dtos.Campaigns;
using CanvasserCash.Application.Interfaces.Campaigns;
using CanvasserCash.core.Configuration;
using CanvasserCash.core.Entities.Campaigns;
using CanvasserCash.core.Entities.ResponseApi.DisplayFormat;
using CanvasserCash.core.Interfaces;
using CanvasserCash.core.QueryFilters.Campaigns;
using CanvasserCash.core.QueryFilters.Pagination;
using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;

namespace CanvasserCash.Application.Services;

/// <summary>
/// Hojas "Cuenta Individual" y "Ranking por Equipos" del Excel original:
/// ganados = suma de billetes de los reportes; canjeados = suma de los canjes; saldo = ganados − canjeados.
/// </summary>
public class AccountService : IAccountService
{
    private const string BrandColor = "#1D3456";
    private const string CashFormat = "#,##0.##";

    private readonly IUnitOfWork _unitOfWork;
    private readonly PaginationOptions _paginationOptions;
    private readonly ITeamScopeService _scope;

    public AccountService(IUnitOfWork unitOfWork, PaginationOptions paginationOptions, ITeamScopeService scope)
    {
        _unitOfWork = unitOfWork;
        _paginationOptions = paginationOptions;
        _scope = scope;
    }

    public async Task<ResponseGetObject> GetAccounts(PaginationQueryFilter pagination, AccountQueryFilter filter)
    {
        var (pageNumber, pageSize) = ServiceResponses.Page(pagination.PageNumber, pagination.PageSize, _paginationOptions);
        var accounts = await BuildAccounts(filter, pagination.SearchCriteria);

        return ServiceResponses.Ok(new PagedResult<CanvasserAccountDto>
        {
            Items = accounts.Skip((pageNumber - 1) * pageSize).Take(pageSize).ToList(),
            TotalRecords = accounts.Count,
            PageNumber = pageNumber,
            PageSize = pageSize
        });
    }

    public async Task<ResponseGetObject> GetAccountDetail(long canvasserId)
    {
        var canvasser = await _unitOfWork.Repository<Canvasser>().GetByIdAsync(canvasserId);
        if (canvasser is null) return ServiceResponses.GetNotFound("Colportor no encontrado.");
        if (!await _scope.CanUseTeamAsync(canvasser.TeamId)) return ServiceResponses.GetForbidden();

        var team = await _unitOfWork.Repository<Team>().GetByIdAsync(canvasser.TeamId);
        var summary = (await BuildAccounts(new AccountQueryFilter { CampaignId = team!.CampaignId }))
            .First(a => a.CanvasserId == canvasserId);

        var reports = await _unitOfWork.Repository<DailyReport>().Query()
            .Where(r => r.CanvasserId == canvasserId)
            .OrderByDescending(r => r.ReportDate)
            .Select(r => new DailyReportDto
            {
                DailyReportId = r.DailyReportId,
                CanvasserId = r.CanvasserId,
                ReportDate = r.ReportDate,
                Hours = r.Hours,
                Presentations = r.Presentations,
                Books = r.Books,
                HasBonus = r.HasBonus,
                Notes = r.Notes,
                EarnedCash = r.EarnedCash,
                CanvasserName = canvasser.FullName,
                TeamId = team.TeamId,
                TeamName = team.Name
            }).ToListAsync();

        var redemptions = await (
            from r in _unitOfWork.Repository<Redemption>().Query()
            join p in _unitOfWork.Repository<Prize>().Query() on r.PrizeId equals p.PrizeId
            where r.CanvasserId == canvasserId
            orderby r.RedemptionDate descending, r.RedemptionId descending
            select new RedemptionDto
            {
                RedemptionId = r.RedemptionId,
                CanvasserId = r.CanvasserId,
                PrizeId = r.PrizeId,
                Quantity = r.Quantity,
                RedemptionDate = r.RedemptionDate,
                Notes = r.Notes,
                UnitPrice = r.UnitPrice,
                Total = r.Total,
                CanvasserName = canvasser.FullName,
                TeamName = team.Name,
                PrizeName = p.Name
            }).ToListAsync();

        return ServiceResponses.Ok(new CanvasserAccountDetailDto
        {
            Summary = summary,
            Reports = reports,
            Redemptions = redemptions
        });
    }

    public async Task<ResponseGetObject> GetTeamRanking(AccountQueryFilter filter) =>
        ServiceResponses.Ok(await BuildTeamRanking(filter));

    public async Task<ResponseGetObject> GetDashboard(AccountQueryFilter filter)
    {
        var campaign = await ResolveCampaign(filter.CampaignId);
        if (campaign is null)
        {
            return ServiceResponses.Ok(new DashboardDto());
        }

        var scoped = new AccountQueryFilter { CampaignId = campaign.CampaignId, TeamId = filter.TeamId };
        var accounts = await BuildAccounts(scoped);
        var teams = await BuildTeamRanking(scoped);

        var canvasserIds = accounts.Select(a => a.CanvasserId).ToList();
        var daily = await _unitOfWork.Repository<DailyReport>().Query()
            .Where(r => canvasserIds.Contains(r.CanvasserId))
            .GroupBy(r => r.ReportDate)
            .Select(g => new DailyTotalDto { Date = g.Key, Earned = g.Sum(r => r.EarnedCash) })
            .OrderBy(d => d.Date)
            .ToListAsync();

        return ServiceResponses.Ok(new DashboardDto
        {
            CampaignId = campaign.CampaignId,
            CampaignName = campaign.Name,
            ActiveCanvassers = accounts.Count(a => a.IsActive),
            ReportCount = accounts.Sum(a => a.ReportCount),
            TotalHours = accounts.Sum(a => a.TotalHours),
            TotalPresentations = accounts.Sum(a => a.TotalPresentations),
            TotalBooks = accounts.Sum(a => a.TotalBooks),
            TotalEarned = accounts.Sum(a => a.TotalEarned),
            TotalRedeemed = accounts.Sum(a => a.TotalRedeemed),
            Balance = accounts.Sum(a => a.Balance),
            Teams = teams,
            TopCanvassers = accounts.OrderByDescending(a => a.TotalEarned).Take(10).ToList(),
            Daily = daily.TakeLast(30).ToList()
        });
    }

    public async Task<List<CanvasserAccountDto>> BuildAccounts(AccountQueryFilter filter, string? search = null)
    {
        var campaign = await ResolveCampaign(filter.CampaignId);
        if (campaign is null) return [];

        var query =
            from c in _unitOfWork.Repository<Canvasser>().Query()
            join t in _unitOfWork.Repository<Team>().Query() on c.TeamId equals t.TeamId
            where t.CampaignId == campaign.CampaignId
            select new { c, t };

        var allowed = await _scope.GetAllowedTeamIdsAsync();
        if (allowed is not null) query = query.Where(x => allowed.Contains(x.t.TeamId));
        if (filter.TeamId.HasValue) query = query.Where(x => x.t.TeamId == filter.TeamId.Value);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(x => x.c.FullName.ToLower().Contains(term));
        }

        var canvassers = await query.Select(x => new { x.c.CanvasserId, x.c.FullName, x.c.IsActive, x.t.TeamId, TeamName = x.t.Name }).ToListAsync();
        var ids = canvassers.Select(c => c.CanvasserId).ToList();

        var reports = await _unitOfWork.Repository<DailyReport>().Query()
            .Where(r => ids.Contains(r.CanvasserId))
            .GroupBy(r => r.CanvasserId)
            .Select(g => new
            {
                CanvasserId = g.Key,
                Count = g.Count(),
                Bonus = g.Count(r => r.HasBonus),
                Hours = g.Sum(r => r.Hours),
                Presentations = g.Sum(r => r.Presentations),
                Books = g.Sum(r => r.Books),
                Earned = g.Sum(r => r.EarnedCash)
            })
            .ToDictionaryAsync(x => x.CanvasserId);

        var redeemed = await _unitOfWork.Repository<Redemption>().Query()
            .Where(r => ids.Contains(r.CanvasserId))
            .GroupBy(r => r.CanvasserId)
            .Select(g => new { CanvasserId = g.Key, Total = g.Sum(r => r.Total) })
            .ToDictionaryAsync(x => x.CanvasserId, x => x.Total);

        return canvassers
            .Select(c =>
            {
                reports.TryGetValue(c.CanvasserId, out var r);
                var spent = redeemed.GetValueOrDefault(c.CanvasserId);
                var earned = r?.Earned ?? 0;
                return new CanvasserAccountDto
                {
                    CanvasserId = c.CanvasserId,
                    FullName = c.FullName,
                    TeamId = c.TeamId,
                    TeamName = c.TeamName,
                    IsActive = c.IsActive,
                    ReportCount = r?.Count ?? 0,
                    BonusCount = r?.Bonus ?? 0,
                    TotalHours = r?.Hours ?? 0,
                    TotalPresentations = r?.Presentations ?? 0,
                    TotalBooks = r?.Books ?? 0,
                    TotalEarned = earned,
                    TotalRedeemed = spent,
                    Balance = earned - spent
                };
            })
            .OrderBy(a => a.TeamName).ThenBy(a => a.FullName)
            .ToList();
    }

    public async Task<List<TeamRankingDto>> BuildTeamRanking(AccountQueryFilter filter)
    {
        var campaign = await ResolveCampaign(filter.CampaignId);
        if (campaign is null) return [];

        // El ranking compara equipos: se muestran todos los de la campaña aunque el usuario sea líder.
        var teams = await _unitOfWork.Repository<Team>().Query()
            .Where(t => t.CampaignId == campaign.CampaignId && t.IsActive)
            .Select(t => new { t.TeamId, t.Name })
            .ToListAsync();

        var accounts = await BuildAccountsUnscoped(campaign.CampaignId);

        var ranking = teams
            .Select(t =>
            {
                var members = accounts.Where(a => a.TeamId == t.TeamId).ToList();
                return new TeamRankingDto
                {
                    TeamId = t.TeamId,
                    TeamName = t.Name,
                    ActiveMembers = members.Count(m => m.IsActive),
                    TotalHours = members.Sum(m => m.TotalHours),
                    TotalPresentations = members.Sum(m => m.TotalPresentations),
                    TotalBooks = members.Sum(m => m.TotalBooks),
                    TotalEarned = members.Sum(m => m.TotalEarned),
                    TotalRedeemed = members.Sum(m => m.TotalRedeemed),
                    Balance = members.Sum(m => m.Balance)
                };
            })
            .OrderByDescending(t => t.TotalEarned).ThenBy(t => t.TeamName)
            .ToList();

        for (var i = 0; i < ranking.Count; i++)
        {
            ranking[i].Position = i + 1;
        }

        return filter.TeamId.HasValue ? ranking.Where(r => r.TeamId == filter.TeamId.Value).ToList() : ranking;
    }

    public async Task<byte[]> ExportAccountsExcel(AccountQueryFilter filter)
    {
        var campaign = await ResolveCampaign(filter.CampaignId);
        var rows = await BuildAccounts(filter);

        using var workbook = new XLWorkbook();
        var sheet = workbook.Worksheets.Add("Cuenta Individual");
        string[] headers = ["Nombre del Colportor", "Equipo", "Reportes", "Total Horas", "Total Presentaciones", "Total Libros",
            "Bonos", "Total ColporCash Ganados", "ColporCash Canjeados", "Saldo Disponible"];
        var row = WriteHeader(sheet, "CUENTA INDIVIDUAL", campaign?.Name, headers);

        foreach (var a in rows)
        {
            sheet.Cell(row, 1).Value = a.FullName;
            sheet.Cell(row, 2).Value = a.TeamName;
            sheet.Cell(row, 3).Value = a.ReportCount;
            sheet.Cell(row, 4).Value = a.TotalHours;
            sheet.Cell(row, 5).Value = a.TotalPresentations;
            sheet.Cell(row, 6).Value = a.TotalBooks;
            sheet.Cell(row, 7).Value = a.BonusCount;
            sheet.Cell(row, 8).Value = a.TotalEarned;
            sheet.Cell(row, 9).Value = a.TotalRedeemed;
            sheet.Cell(row, 10).Value = a.Balance;
            row++;
        }

        WriteTotals(sheet, row, headers.Length, firstDataRow: 5, fromColumn: 3, label: "TOTAL GENERAL");
        return Finish(workbook, sheet, headers.Length);
    }

    public async Task<byte[]> ExportRankingExcel(AccountQueryFilter filter)
    {
        var campaign = await ResolveCampaign(filter.CampaignId);
        var rows = await BuildTeamRanking(filter);

        using var workbook = new XLWorkbook();
        var sheet = workbook.Worksheets.Add("Ranking por Equipos");
        string[] headers = ["Posición", "Nombre del Equipo", "Integrantes Activos", "Total Horas Equipo", "Total Presentaciones Equipo",
            "Total Libros Equipo", "Total ColporCash Ganados", "ColporCash Canjeados Equipo", "Saldo Disponible Equipo"];
        var row = WriteHeader(sheet, "RANKING POR EQUIPOS", campaign?.Name, headers);

        foreach (var t in rows)
        {
            sheet.Cell(row, 1).Value = t.Position;
            sheet.Cell(row, 2).Value = t.TeamName;
            sheet.Cell(row, 3).Value = t.ActiveMembers;
            sheet.Cell(row, 4).Value = t.TotalHours;
            sheet.Cell(row, 5).Value = t.TotalPresentations;
            sheet.Cell(row, 6).Value = t.TotalBooks;
            sheet.Cell(row, 7).Value = t.TotalEarned;
            sheet.Cell(row, 8).Value = t.TotalRedeemed;
            sheet.Cell(row, 9).Value = t.Balance;
            row++;
        }

        WriteTotals(sheet, row, headers.Length, firstDataRow: 5, fromColumn: 3, label: "TOTAL CAMPAÑA");
        return Finish(workbook, sheet, headers.Length);
    }

    private Task<List<CanvasserAccountDto>> BuildAccountsUnscoped(long campaignId) =>
        new AccountService(_unitOfWork, _paginationOptions, UnrestrictedScope.Instance)
            .BuildAccounts(new AccountQueryFilter { CampaignId = campaignId });

    private async Task<Campaign?> ResolveCampaign(long? campaignId)
    {
        var campaigns = _unitOfWork.Repository<Campaign>().Query();
        return campaignId.HasValue
            ? await campaigns.FirstOrDefaultAsync(c => c.CampaignId == campaignId.Value)
            : await campaigns.OrderByDescending(c => c.IsActive).ThenByDescending(c => c.StartDate).FirstOrDefaultAsync();
    }

    private static int WriteHeader(IXLWorksheet sheet, string title, string? campaignName, string[] headers)
    {
        sheet.Cell(1, 1).Value = title;
        sheet.Range(1, 1, 1, headers.Length).Merge().Style.Font.SetBold().Font.SetFontSize(14)
            .Font.SetFontColor(XLColor.FromHtml(BrandColor));
        sheet.Cell(2, 1).Value = $"Campaña: {campaignName ?? "—"}";
        sheet.Cell(3, 1).Value = $"Generado: {BoliviaTime.Now:dd/MM/yyyy HH:mm}";

        for (var i = 0; i < headers.Length; i++)
        {
            sheet.Cell(4, i + 1).Value = headers[i];
        }

        sheet.Range(4, 1, 4, headers.Length).Style
            .Font.SetBold().Font.SetFontColor(XLColor.White)
            .Fill.SetBackgroundColor(XLColor.FromHtml(BrandColor))
            .Alignment.SetWrapText().Alignment.SetVertical(XLAlignmentVerticalValues.Center);
        return 5;
    }

    private static void WriteTotals(IXLWorksheet sheet, int row, int columns, int firstDataRow, int fromColumn, string label)
    {
        sheet.Cell(row, 1).Value = label;
        for (var col = fromColumn; col <= columns; col++)
        {
            var letter = XLHelper.GetColumnLetterFromNumber(col);
            sheet.Cell(row, col).FormulaA1 = row > firstDataRow ? $"SUBTOTAL(9,{letter}{firstDataRow}:{letter}{row - 1})" : "0";
        }
        sheet.Range(row, 1, row, columns).Style.Font.SetBold()
            .Border.SetTopBorder(XLBorderStyleValues.Thin);
        sheet.Range(firstDataRow, fromColumn, row, columns).Style.NumberFormat.Format = CashFormat;
    }

    private static byte[] Finish(XLWorkbook workbook, IXLWorksheet sheet, int columns)
    {
        sheet.Range(4, 1, Math.Max(sheet.LastRowUsed()!.RowNumber() - 1, 4), columns).SetAutoFilter();
        sheet.Columns(1, columns).AdjustToContents(4, 200);
        sheet.SheetView.FreezeRows(4);
        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    private sealed class UnrestrictedScope : ITeamScopeService
    {
        public static readonly UnrestrictedScope Instance = new();
        public bool IsAdmin => true;
        public Task<HashSet<long>?> GetAllowedTeamIdsAsync() => Task.FromResult<HashSet<long>?>(null);
        public Task<bool> CanUseTeamAsync(long teamId) => Task.FromResult(true);
    }
}
