namespace CanvasserCash.Application.Dtos.Campaigns;

public class CanvasserDto
{
    public long CanvasserId { get; set; }
    public long TeamId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string? DocumentNumber { get; set; }
    public string? Phone { get; set; }
    public bool IsActive { get; set; }

    // Solo lectura.
    public string? TeamName { get; set; }
    public long CampaignId { get; set; }
}
