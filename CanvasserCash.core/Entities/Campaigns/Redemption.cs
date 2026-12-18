namespace CanvasserCash.core.Entities.Campaigns;

/// <summary>Canje de ColporCash por un premio. Descuenta el saldo del colportor.</summary>
public class Redemption
{
    public long RedemptionId { get; set; }
    public long CanvasserId { get; set; }
    public long PrizeId { get; set; }
    public int Quantity { get; set; }
    /// <summary>Precio del premio al momento del canje (si luego cambia el precio, el canje no cambia).</summary>
    public decimal UnitPrice { get; set; }
    public decimal Total { get; set; }
    public DateOnly RedemptionDate { get; set; }
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public long? CreatedById { get; set; }
}
