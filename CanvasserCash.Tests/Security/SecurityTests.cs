using System.Net;
using CanvasserCash.Tests.Infrastructure;

namespace CanvasserCash.Tests.Security;

/// <summary>
/// CU de seguridad: login, roles, menú por rol, y borrado en cascada de las tablas de seguridad
/// (usuario → roles, rol → permisos/menús/usuarios, menú padre → hijos).
/// </summary>
public class SecurityTests(ApiFactory factory) : ApiTestBase(factory)
{
    private static Task<long> Count(string sql, long id) => TestDatabase.ScalarAsync<long>(sql, ("id", id));

    private async Task<long> RoleId(string name)
    {
        var roles = (await Admin.Get("/api/Roles?pageSize=100")).ShouldBe(HttpStatusCode.OK).Items;
        return roles.Single(r => r!["name"]!.GetValue<string>() == name)!["roleId"]!.GetValue<long>();
    }

    private async Task<(long Id, string Username)> CreateUser(string role = "Lider de Equipo")
    {
        var username = Unique("user").Replace(" ", "");
        var id = (await Admin.Post("/api/AppUsers", new
        {
            firstName = "Prueba",
            lastName = "Usuario",
            email = $"{username}@colporcash.test",
            username,
            password = "Prueba123!",
            isActive = true,
        })).ShouldBe(HttpStatusCode.Created).Id;
        (await Admin.Post($"/api/AppUsers/{id}/roles/{await RoleId(role)}")).ShouldBe(HttpStatusCode.Created);
        return (id, username);
    }

    private Task<ApiResult> Login(string username, string password) =>
        Factory.Anonymous().Post("/api/Auth/login", new { usernameOrEmail = username, password });

    // ---------- Autenticación ----------

    [Theory]
    [InlineData(ApiFactory.AdminUser, "Administrador")]
    [InlineData(ApiFactory.LeaderUser, "Lider de Equipo")]
    [InlineData(ApiFactory.MbosUser, "M-BOS")]
    public async Task Los_usuarios_semilla_inician_sesion_con_su_rol(string username, string role)
    {
        var login = (await Login(username, ApiFactory.Passwords[username])).ShouldBe(HttpStatusCode.OK);
        Assert.Contains(role, login.Data["roles"]!.AsArray().Select(r => r!.GetValue<string>()));
        Assert.False(string.IsNullOrEmpty(login.Data["accessToken"]!.GetValue<string>()));
        Assert.False(string.IsNullOrEmpty(login.Data["refreshToken"]!.GetValue<string>()));
    }

    [Fact]
    public async Task Rechaza_contraseña_incorrecta_y_usuario_inexistente()
    {
        (await Login(ApiFactory.AdminUser, "incorrecta")).ShouldBe(HttpStatusCode.Unauthorized);
        (await Login("nadie", "admin123")).ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Refresh_renueva_el_token_y_logout_lo_invalida()
    {
        var login = (await Login(ApiFactory.AdminUser, "admin123")).ShouldBe(HttpStatusCode.OK);
        var refreshToken = login.Data["refreshToken"]!.GetValue<string>();

        var refreshed = (await Factory.Anonymous().Post("/api/Auth/refresh", new { refreshToken })).ShouldBe(HttpStatusCode.OK);
        var newRefresh = refreshed.Data["refreshToken"]!.GetValue<string>();

        (await Factory.Anonymous().Post("/api/Auth/logout", new { refreshToken = newRefresh })).ShouldBe(HttpStatusCode.OK);
        (await Factory.Anonymous().Post("/api/Auth/refresh", new { refreshToken = newRefresh })).ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Theory]
    [InlineData("/api/Campaigns")]
    [InlineData("/api/DailyReports")]
    [InlineData("/api/Redemptions")]
    [InlineData("/api/AppUsers")]
    [InlineData("/api/Menus/my-menu")]
    public async Task Sin_token_responde_401(string url) =>
        (await Factory.Anonymous().Get(url)).ShouldBe(HttpStatusCode.Unauthorized);

    // ---------- Autorización por rol ----------

    [Theory]
    [InlineData("/api/AppUsers")]
    [InlineData("/api/Roles")]
    [InlineData("/api/Permissions")]
    [InlineData("/api/Menus")]
    [InlineData("/api/AuditLogs")]
    public async Task El_lider_no_entra_a_administracion(string url)
    {
        (await Leader.Get(url)).ShouldBe(HttpStatusCode.Forbidden);
        (await Admin.Get(url)).ShouldBe(HttpStatusCode.OK);
        (await Mbos.Get(url)).ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task El_lider_no_puede_crearse_usuarios_ni_darse_roles()
    {
        (await Leader.Post("/api/AppUsers", new { firstName = "X", lastName = "Y", email = "x@y.z", username = "hacker", password = "Hacker123!", isActive = true }))
            .ShouldBe(HttpStatusCode.Forbidden);
        (await Leader.Post($"/api/AppUsers/{LeaderId}/roles/{await RoleId("Administrador")}")).ShouldBe(HttpStatusCode.Forbidden);
        (await Leader.Post("/api/Roles", new { name = "Super", isActive = true })).ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Cada_rol_ve_su_menu()
    {
        static IEnumerable<string> Routes(ApiResult menu) => menu.Data.AsArray()
            .SelectMany(m => new[] { m!["route"]?.GetValue<string>() }
                .Concat(m!["children"]?.AsArray().Select(c => c!["route"]?.GetValue<string>()) ?? []))
            .Where(r => !string.IsNullOrEmpty(r))!;

        var leader = Routes((await Leader.Get("/api/Menus/my-menu")).ShouldBe(HttpStatusCode.OK)).ToList();
        Assert.Contains("/daily-reports", leader);
        Assert.Contains("/accounts", leader);
        Assert.Contains("/ranking", leader);
        Assert.Contains("/catalogs/canvassers", leader);
        Assert.DoesNotContain("/redemptions", leader);
        Assert.DoesNotContain("/admin/users", leader);

        var admin = Routes((await Admin.Get("/api/Menus/my-menu")).ShouldBe(HttpStatusCode.OK)).ToList();
        Assert.Contains("/redemptions", admin);
        Assert.Contains("/catalogs/campaigns", admin);
        Assert.Contains("/catalogs/prizes", admin);
    }

    // ---------- Varios líderes por equipo ----------

    private async Task<ApiClient> ClientFor(string username)
    {
        var login = (await Login(username, "Prueba123!")).ShouldBe(HttpStatusCode.OK);
        var http = Factory.CreateClient();
        http.Bearer(login.Data["accessToken"]!.GetValue<string>());
        return new ApiClient(http);
    }

    [Fact]
    public async Task Un_equipo_con_dos_lideres_ambos_suben_y_ven_solo_su_equipo()
    {
        var (belenId, belen) = await CreateUser();
        var (pavelId, pavel) = await CreateUser();
        var campaignId = await CreateCampaign();
        var teamId = (await Admin.Post("/api/Teams", TeamBody(campaignId, Unique("Centinelas"), [belenId, pavelId])))
            .ShouldBe(HttpStatusCode.Created).Id;
        var otherTeamId = await CreateTeam(campaignId);
        var otherCanvasser = await CreateCanvasser(otherTeamId);

        var team = (await Admin.Get($"/api/Teams?campaignId={campaignId}")).Items.Single(t => t!["teamId"]!.GetValue<long>() == teamId)!;
        Assert.Equal([belenId, pavelId], team["leaderUserIds"]!.AsArray().Select(x => x!.GetValue<long>()).Order());

        var asBelen = await ClientFor(belen);
        var asPavel = await ClientFor(pavel);

        // Belén registra un colportor y su reporte; Pavel lo ve y puede corregirlo.
        var canvasserId = await CreateCanvasser(teamId, asBelen);
        var reportId = await CreateReport(canvasserId, "2026-02-01", hours: 2, client: asBelen);
        var seenByPavel = (await asPavel.Get($"/api/DailyReports?campaignId={campaignId}")).ShouldBe(HttpStatusCode.OK).Items;
        Assert.Equal([reportId], seenByPavel.Select(r => r!["dailyReportId"]!.GetValue<long>()));
        (await asPavel.Put($"/api/DailyReports/{reportId}", ReportBody(canvasserId, "2026-02-01", hours: 3))).ShouldBe(HttpStatusCode.OK);

        // Ninguno de los dos ve ni toca el otro equipo.
        foreach (var leader in new[] { asBelen, asPavel })
        {
            Assert.Equal([teamId], (await leader.Get($"/api/Teams?campaignId={campaignId}")).Items.Select(t => t!["teamId"]!.GetValue<long>()));
            (await PostReport(otherCanvasser, "2026-02-01", hours: 1, client: leader)).ShouldBe(HttpStatusCode.Forbidden);
            (await leader.Get($"/api/Accounts/{otherCanvasser}")).ShouldBe(HttpStatusCode.Forbidden);
        }

        // Si se le quita el equipo a Pavel, pierde el acceso; Belén lo conserva.
        (await Admin.Put($"/api/Teams/{teamId}", TeamBody(campaignId, team["name"]!.GetValue<string>(), [belenId]))).ShouldBe(HttpStatusCode.OK);
        asPavel = await ClientFor(pavel);
        Assert.Empty((await asPavel.Get($"/api/DailyReports?campaignId={campaignId}")).Items);
        (await PostReport(canvasserId, "2026-02-02", hours: 1, client: asPavel)).ShouldBe(HttpStatusCode.Forbidden);
        (await PostReport(canvasserId, "2026-02-02", hours: 1, client: asBelen)).ShouldBe(HttpStatusCode.Created);
    }

    [Fact]
    public async Task Un_lider_de_dos_equipos_ve_ambos()
    {
        var (userId, username) = await CreateUser();
        var campaignId = await CreateCampaign();
        var teamA = await CreateTeam(campaignId, userId);
        var teamB = await CreateTeam(campaignId, userId);
        await CreateTeam(campaignId);

        var client = await ClientFor(username);
        var teams = (await client.Get($"/api/Teams?campaignId={campaignId}")).Items.Select(t => t!["teamId"]!.GetValue<long>()).Order();
        Assert.Equal(new[] { teamA, teamB }.Order(), teams);
    }

    [Fact]
    public async Task Rechaza_lider_inexistente_y_borrar_el_equipo_quita_sus_lideres()
    {
        var campaignId = await CreateCampaign();
        (await Admin.Post("/api/Teams", TeamBody(campaignId, Unique("Equipo"), [LeaderId, 999999]))).ShouldBe(HttpStatusCode.BadRequest);

        var (userId, _) = await CreateUser();
        var teamId = await CreateTeam(campaignId, userId);
        (await Admin.Delete($"/api/Teams/{teamId}")).ShouldBe(HttpStatusCode.OK);
        Assert.Equal(0, await Count("SELECT COUNT(*) FROM team_leader WHERE team_id = @id", teamId));
        // Ya no lidera nada: ahora sí se puede borrar.
        (await Admin.Delete($"/api/AppUsers/{userId}")).ShouldBe(HttpStatusCode.OK);
    }

    // ---------- Borrado en cascada de seguridad ----------

    [Fact]
    public async Task Borrar_un_usuario_sin_historial_borra_en_cascada_sus_roles_y_sesiones()
    {
        var (userId, username) = await CreateUser();
        (await Login(username, "Prueba123!")).ShouldBe(HttpStatusCode.OK); // crea un refresh token

        (await Admin.Delete($"/api/AppUsers/{userId}")).ShouldBe(HttpStatusCode.OK);
        Assert.Equal(0, await Count("SELECT COUNT(*) FROM app_user_role WHERE app_user_id = @id", userId));
        Assert.Equal(0, await Count("SELECT COUNT(*) FROM refresh_token WHERE app_user_id = @id", userId));
        (await Login(username, "Prueba123!")).ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Usuario_que_lidera_un_equipo_no_se_borra_se_desactiva()
    {
        var (userId, _) = await CreateUser();
        var campaignId = await CreateCampaign();
        var teamId = await CreateTeam(campaignId, userId);

        (await Admin.Delete($"/api/AppUsers/{userId}")).ShouldBe(HttpStatusCode.BadRequest).ShouldMention("Desactívelo");
        var team = (await Admin.Get($"/api/Teams?campaignId={campaignId}")).Items.Single()!;
        Assert.Contains(userId, team["leaderUserIds"]!.AsArray().Select(x => x!.GetValue<long>()));
        Assert.Equal(teamId, team["teamId"]!.GetValue<long>());
    }

    [Fact]
    public async Task Usuario_que_registro_reportes_no_se_borra()
    {
        var (userId, username) = await CreateUser();
        var campaignId = await CreateCampaign();
        var canvasserId = await CreateCanvasser(await CreateTeam(campaignId, userId));

        var login = (await Login(username, "Prueba123!")).ShouldBe(HttpStatusCode.OK);
        var http = Factory.CreateClient();
        http.Bearer(login.Data["accessToken"]!.GetValue<string>());
        await CreateReport(canvasserId, "2026-02-01", hours: 1, client: new ApiClient(http));

        // Le quitamos el equipo: aun así su firma está en el reporte.
        var team = (await Admin.Get($"/api/Teams?campaignId={campaignId}")).Items.Single()!;
        (await Admin.Put($"/api/Teams/{team["teamId"]!.GetValue<long>()}", TeamBody(campaignId, team["name"]!.GetValue<string>())))
            .ShouldBe(HttpStatusCode.OK);

        (await Admin.Delete($"/api/AppUsers/{userId}")).ShouldBe(HttpStatusCode.BadRequest).ShouldMention("Desactívelo");
        Assert.Equal(10m, await Balance(canvasserId));
    }

    [Fact]
    public async Task Borrar_un_rol_borra_en_cascada_sus_permisos_menus_y_asignaciones()
    {
        var roleId = (await Admin.Post("/api/Roles", new { name = Unique("Rol temporal"), description = "prueba", isActive = true }))
            .ShouldBe(HttpStatusCode.Created).Id;
        var permissionId = await TestDatabase.ScalarAsync<long>("SELECT permission_id FROM permission WHERE code = 'visita'");
        var menuId = await TestDatabase.ScalarAsync<long>("SELECT menu_id FROM menu WHERE route = '/ranking'");
        (await Admin.Post($"/api/Roles/{roleId}/permissions/{permissionId}")).ShouldBe(HttpStatusCode.Created);
        (await Admin.Post($"/api/Roles/{roleId}/menus/{menuId}")).ShouldBe(HttpStatusCode.Created);
        var (userId, _) = await CreateUser();
        (await Admin.Post($"/api/AppUsers/{userId}/roles/{roleId}")).ShouldBe(HttpStatusCode.Created);

        (await Admin.Delete($"/api/Roles/{roleId}")).ShouldBe(HttpStatusCode.OK);

        Assert.Equal(0, await Count("SELECT COUNT(*) FROM role_permission WHERE role_id = @id", roleId));
        Assert.Equal(0, await Count("SELECT COUNT(*) FROM menu_role WHERE role_id = @id", roleId));
        Assert.Equal(0, await Count("SELECT COUNT(*) FROM app_user_role WHERE role_id = @id", roleId));
        // Lo compartido sigue existiendo: el permiso, el menú, el usuario y su otro rol.
        Assert.Equal(1, await Count("SELECT COUNT(*) FROM permission WHERE permission_id = @id", permissionId));
        Assert.Equal(1, await Count("SELECT COUNT(*) FROM menu WHERE menu_id = @id", menuId));
        Assert.Equal(1, await Count("SELECT COUNT(*) FROM app_user_role WHERE app_user_id = @id", userId));
    }

    [Fact]
    public async Task Borrar_un_menu_padre_borra_en_cascada_sus_hijos_y_sus_asignaciones()
    {
        var parentId = (await Admin.Post("/api/Menus", new { name = Unique("Grupo"), translationKey = "nav.settings", icon = "settings", displayOrder = 99, isActive = true }))
            .ShouldBe(HttpStatusCode.Created).Id;
        var childId = (await Admin.Post("/api/Menus", new { name = Unique("Hijo"), translationKey = "nav.teams", route = "/tmp-child", icon = "team", parentMenuId = parentId, displayOrder = 1, isActive = true }))
            .ShouldBe(HttpStatusCode.Created).Id;
        var roleId = await RoleId("Administrador");
        (await Admin.Post($"/api/Roles/{roleId}/menus/{parentId}")).ShouldBe(HttpStatusCode.Created);
        (await Admin.Post($"/api/Roles/{roleId}/menus/{childId}")).ShouldBe(HttpStatusCode.Created);

        (await Admin.Delete($"/api/Menus/{parentId}")).ShouldBe(HttpStatusCode.OK);

        Assert.Equal(0, await Count("SELECT COUNT(*) FROM menu WHERE menu_id = @id", childId));
        Assert.Equal(0, await Count("SELECT COUNT(*) FROM menu_role WHERE menu_id = @id", childId));
        Assert.Equal(0, await Count("SELECT COUNT(*) FROM menu_role WHERE menu_id = @id", parentId));
    }

    [Fact]
    public async Task Borrar_un_permiso_lo_quita_de_los_roles_en_cascada()
    {
        var permissionId = (await Admin.Post("/api/Permissions", new { code = Unique("tmp").Replace(" ", "_"), name = "Temporal", module = "pruebas", isActive = true }))
            .ShouldBe(HttpStatusCode.Created).Id;
        var roleId = await RoleId("Administrador");
        (await Admin.Post($"/api/Roles/{roleId}/permissions/{permissionId}")).ShouldBe(HttpStatusCode.Created);

        (await Admin.Delete($"/api/Permissions/{permissionId}")).ShouldBe(HttpStatusCode.OK);
        Assert.Equal(0, await Count("SELECT COUNT(*) FROM role_permission WHERE permission_id = @id", permissionId));
        (await Admin.Get("/api/Campaigns")).ShouldBe(HttpStatusCode.OK); // el admin conserva sus otros permisos
    }

    [Fact]
    public async Task Permiso_usado_por_un_menu_no_se_borra_hasta_quitar_el_menu()
    {
        var permissionId = (await Admin.Post("/api/Permissions", new { code = Unique("menu").Replace(" ", "_"), name = "Del menú", module = "pruebas", isActive = true }))
            .ShouldBe(HttpStatusCode.Created).Id;
        var menuId = (await Admin.Post("/api/Menus", new { name = Unique("Protegido"), route = "/tmp-protegido", icon = "settings", displayOrder = 98, isActive = true, permissionId }))
            .ShouldBe(HttpStatusCode.Created).Id;

        (await Admin.Delete($"/api/Permissions/{permissionId}")).ShouldBe(HttpStatusCode.BadRequest).ShouldMention("menú");
        (await Admin.Delete($"/api/Menus/{menuId}")).ShouldBe(HttpStatusCode.OK);
        (await Admin.Delete($"/api/Permissions/{permissionId}")).ShouldBe(HttpStatusCode.OK);
    }
}
