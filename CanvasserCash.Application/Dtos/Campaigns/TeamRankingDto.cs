namespace CanvasserCash.Application.Dtos.Campaigns;

/// <summary>Una fila del "Ranking por Equipos".</summary>
public class TeamRankingDto
{
    public int Position { get; set; }
    public long TeamId { get; set; }
    public string TeamName { get; set; } = string.Empty;
    public int ActiveMembers { get; set; }
    public decimal TotalHours { get; set; }
    public int TotalPresentations { get; set; }
    public int TotalBooks { get; set; }
    public decimal TotalEarned { get; set; }
    public decimal TotalRedeemed { get; set; }
    public decimal Balance { get; set; }
}
