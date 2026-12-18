namespace CanvasserCash.core.Entities.Campaigns;

/// <summary>
/// Una campaña de colportaje. Cada campaña tiene sus propios equipos, colportores, premios y
/// su tabla de valores (cuántos ColporCash vale cada actividad). Los saldos no pasan de una
/// campaña a otra.
/// </summary>
public class Campaign
{
    public long CampaignId { get; set; }
    public string Name { get; set; } = string.Empty;
    public DateOnly StartDate { get; set; }
    public DateOnly? EndDate { get; set; }

    /// <summary>ColporCash por cada hora trabajada.</summary>
    public decimal HourValue { get; set; }
    /// <summary>ColporCash por cada presentación realizada.</summary>
    public decimal PresentationValue { get; set; }
    /// <summary>ColporCash por cada libro entregado.</summary>
    public decimal BookValue { get; set; }
    /// <summary>ColporCash del bono extra cuando el reporte del día lo marca.</summary>
    public decimal BonusValue { get; set; }
    /// <summary>Texto de la meta que da derecho al bono (ej. "30 presentaciones / 10 horas").</summary>
    public string? BonusGoal { get; set; }

    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
