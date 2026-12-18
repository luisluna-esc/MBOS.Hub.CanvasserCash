namespace CanvasserCash.Application.Dtos.Campaigns;

public class DashboardDto
{
    public long? CampaignId { get; set; }
    public string? CampaignName { get; set; }
    public int ActiveCanvassers { get; set; }
    public int ReportCount { get; set; }
    public decimal TotalHours { get; set; }
    public int TotalPresentations { get; set; }
    public int TotalBooks { get; set; }
    public decimal TotalEarned { get; set; }
    public decimal TotalRedeemed { get; set; }
    public decimal Balance { get; set; }
    public List<TeamRankingDto> Teams { get; set; } = [];
    public List<CanvasserAccountDto> TopCanvassers { get; set; } = [];
    public List<DailyTotalDto> Daily { get; set; } = [];
}

public class DailyTotalDto
{
    public DateOnly Date { get; set; }
    public decimal Earned { get; set; }
}
