namespace CanvasserCash.core.Entities.Campaigns;

/// <summary>
/// Líder de un equipo: usuario con rol "Lider de Equipo" que registra y ve los reportes de ese equipo.
/// Un equipo puede tener varios líderes y un usuario puede liderar varios equipos.
/// </summary>
public class TeamLeader
{
    public long TeamId { get; set; }
    public long AppUserId { get; set; }
}
