namespace CanvasserCash.Application.Dtos.Campaigns;

public class TeamDto
{
    public long TeamId { get; set; }
    public long CampaignId { get; set; }
    public string Name { get; set; } = string.Empty;
    public long? LeaderUserId { get; set; }
    public bool IsActive { get; set; }

    // Solo lectura (se llenan al listar).
    public string? CampaignName { get; set; }
    public string? LeaderName { get; set; }
    public int CanvasserCount { get; set; }
}
