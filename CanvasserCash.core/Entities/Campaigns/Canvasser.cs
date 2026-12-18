namespace CanvasserCash.core.Entities.Campaigns;

/// <summary>Colportor: participante de un equipo en una campaña.</summary>
public class Canvasser
{
    public long CanvasserId { get; set; }
    public long TeamId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string? DocumentNumber { get; set; }
    public string? Phone { get; set; }
    public bool IsActive { get; set; } = true;
}
