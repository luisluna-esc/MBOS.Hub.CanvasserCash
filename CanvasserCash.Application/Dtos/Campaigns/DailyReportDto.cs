namespace CanvasserCash.Application.Dtos.Campaigns;

public class DailyReportDto
{
    public long DailyReportId { get; set; }
    public long CanvasserId { get; set; }
    public DateOnly ReportDate { get; set; }
    public decimal Hours { get; set; }
    public int Presentations { get; set; }
    public int Books { get; set; }
    public bool HasBonus { get; set; }
    public string? Notes { get; set; }

    // Solo lectura: lo calcula el servidor.
    public decimal EarnedCash { get; set; }
    public string? CanvasserName { get; set; }
    public long TeamId { get; set; }
    public string? TeamName { get; set; }
}
