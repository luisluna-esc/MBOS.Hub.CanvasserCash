namespace CanvasserCash.Application.Dtos.Campaigns;

/// <summary>Estado de cuenta de un colportor: resumen + movimientos (reportes y canjes).</summary>
public class CanvasserAccountDetailDto
{
    public CanvasserAccountDto Summary { get; set; } = new();
    public List<DailyReportDto> Reports { get; set; } = [];
    public List<RedemptionDto> Redemptions { get; set; } = [];
}
