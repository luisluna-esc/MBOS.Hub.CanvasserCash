namespace CanvasserCash.core.QueryFilters.Campaigns;

public class RedemptionQueryFilter
{
    public long? CampaignId { get; set; }
    public long? TeamId { get; set; }
    public long? CanvasserId { get; set; }
    public long? PrizeId { get; set; }
    public DateOnly? DateFrom { get; set; }
    public DateOnly? DateTo { get; set; }
}
