namespace CanvasserCash.core.Entities.Campaigns;

/// <summary>
/// Reporte diario de un colportor. EarnedCash se calcula en el servidor al guardar, con los
/// valores de la campaña: horas × valor hora + presentaciones × valor presentación +
/// libros × valor libro + (bono si HasBonus).
/// </summary>
public class DailyReport
{
    public long DailyReportId { get; set; }
    public long CanvasserId { get; set; }
    public DateOnly ReportDate { get; set; }
    public decimal Hours { get; set; }
    public int Presentations { get; set; }
    public int Books { get; set; }
    public bool HasBonus { get; set; }
    public decimal EarnedCash { get; set; }
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public long? CreatedById { get; set; }
}
