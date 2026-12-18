namespace CanvasserCash.Application.Dtos.Campaigns;

public class CampaignDto
{
    public long CampaignId { get; set; }
    public string Name { get; set; } = string.Empty;
    public DateOnly StartDate { get; set; }
    public DateOnly? EndDate { get; set; }
    public decimal HourValue { get; set; }
    public decimal PresentationValue { get; set; }
    public decimal BookValue { get; set; }
    public decimal BonusValue { get; set; }
    public string? BonusGoal { get; set; }
    public bool IsActive { get; set; }
}
