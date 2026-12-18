namespace CanvasserCash.Application.Interfaces.Campaigns;

/// <summary>
/// Qué equipos puede ver/editar el usuario actual. Administrador y M-BOS: todos (null).
/// Líder de Equipo: solo los equipos donde es líder.
/// </summary>
public interface ITeamScopeService
{
    bool IsAdmin { get; }
    Task<HashSet<long>?> GetAllowedTeamIdsAsync();
    Task<bool> CanUseTeamAsync(long teamId);
}
