namespace CanvasserCash.Application.Dtos.Campaigns;

/// <summary>Una fila de la "Cuenta Individual": totales del colportor y su saldo.</summary>
public class CanvasserAccountDto
{
    public long CanvasserId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public long TeamId { get; set; }
    public string TeamName { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public int ReportCount { get; set; }
    public int BonusCount { get; set; }
    public decimal TotalHours { get; set; }
    public int TotalPresentations { get; set; }
    public int TotalBooks { get; set; }
    public decimal TotalEarned { get; set; }
    public decimal TotalRedeemed { get; set; }
    public decimal Balance { get; set; }
}
