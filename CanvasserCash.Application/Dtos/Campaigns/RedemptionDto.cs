namespace CanvasserCash.Application.Dtos.Campaigns;

public class RedemptionDto
{
    public long RedemptionId { get; set; }
    public long CanvasserId { get; set; }
    public long PrizeId { get; set; }
    public int Quantity { get; set; }
    public DateOnly RedemptionDate { get; set; }
    public string? Notes { get; set; }

    // Solo lectura.
    public decimal UnitPrice { get; set; }
    public decimal Total { get; set; }
    public string? CanvasserName { get; set; }
    public string? TeamName { get; set; }
    public string? PrizeName { get; set; }
}
