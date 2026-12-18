namespace CanvasserCash.core.Entities.Campaigns;

public class Team
{
    public long TeamId { get; set; }
    public long CampaignId { get; set; }
    public string Name { get; set; } = string.Empty;
    /// <summary>Usuario con rol "Lider de Equipo" que registra los reportes de este equipo.</summary>
    public long? LeaderUserId { get; set; }
    public bool IsActive { get; set; } = true;
}
