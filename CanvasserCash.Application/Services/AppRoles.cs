namespace CanvasserCash.Application.Services;

/// <summary>Nombres de los roles del sistema (deben coincidir con Scrips/seedRoles.sql).</summary>
public static class AppRoles
{
    public const string Superuser = "M-BOS";
    public const string Administrator = "Administrador";
    public const string TeamLeader = "Lider de Equipo";

    /// <summary>Para [Authorize(Roles = ...)] en lo que solo administra el Administrador.</summary>
    public const string Admins = Superuser + "," + Administrator;
}
