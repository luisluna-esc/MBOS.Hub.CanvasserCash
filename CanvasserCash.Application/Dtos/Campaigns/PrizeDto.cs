namespace CanvasserCash.Application.Dtos.Campaigns;

public class PrizeDto
{
    public long PrizeId { get; set; }
    public long CampaignId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public decimal Price { get; set; }
    public int? Stock { get; set; }
    public bool IsActive { get; set; }
}
