namespace CanvasserCash.core.Entities.Campaigns;

/// <summary>Premio de la tienda: se canjea con ColporCash.</summary>
public class Prize
{
    public long PrizeId { get; set; }
    public long CampaignId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public decimal Price { get; set; }
    /// <summary>Unidades disponibles. Null = sin límite.</summary>
    public int? Stock { get; set; }
    public bool IsActive { get; set; } = true;
}
