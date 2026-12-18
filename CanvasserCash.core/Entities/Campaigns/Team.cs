namespace CanvasserCash.core.Entities.Campaigns;

public class Team
{
    public long TeamId { get; set; }
    public long CampaignId { get; set; }
    public string Name { get; set; } = string.Empty;
    // Los líderes están en TeamLeader (un equipo puede tener varios).
    public bool IsActive { get; set; } = true;
}
