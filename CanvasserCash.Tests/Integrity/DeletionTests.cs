using System.Net;
using CanvasserCash.Tests.Infrastructure;

namespace CanvasserCash.Tests.Integrity;

/// <summary>
/// Eliminación en cadena del dominio. La regla es RESTRICT (no cascada): un registro con historial
/// no se borra, se desactiva, para que nunca desaparezcan ColporCash ganados o canjeados. Se puede
/// desarmar una campaña de abajo hacia arriba, y en ningún paso el saldo de un colportor queda negativo.
/// </summary>
public class DeletionTests(ApiFactory factory) : ApiTestBase(factory)
{
    private static Task<long> Count(string table, string column, long id) =>
        TestDatabase.ScalarAsync<long>($"SELECT COUNT(*) FROM {table} WHERE {column} = @id", ("id", id));

    [Fact]
    public async Task Campaña_con_historial_no_se_borra_y_se_desarma_de_abajo_hacia_arriba()
    {
        var (campaignId, teamId, canvasserId) = await CreateScenario();
        var reportId = await CreateReport(canvasserId, "2026-02-01", books: 4); // 200
        var prizeId = await CreatePrize(campaignId, price: 50, stock: 3);
        var redemptionId = (await PostRedemption(canvasserId, prizeId)).ShouldBe(HttpStatusCode.Created).Id;

        // De arriba hacia abajo todo está bloqueado y nada se pierde.
        (await Admin.Delete($"/api/Campaigns/{campaignId}")).ShouldBe(HttpStatusCode.BadRequest).ShouldMention("Desactívela");
        (await Admin.Delete($"/api/Teams/{teamId}")).ShouldBe(HttpStatusCode.BadRequest).ShouldMention("Desactívelo");
        (await Admin.Delete($"/api/Canvassers/{canvasserId}")).ShouldBe(HttpStatusCode.BadRequest).ShouldMention("Desactívelo");
        (await Admin.Delete($"/api/Prizes/{prizeId}")).ShouldBe(HttpStatusCode.BadRequest).ShouldMention("Desactívelo");
        Assert.Equal(150m, await Balance(canvasserId));

        // De abajo hacia arriba sí se puede.
        (await Admin.Delete($"/api/Redemptions/{redemptionId}")).ShouldBe(HttpStatusCode.OK);
        (await Admin.Delete($"/api/DailyReports/{reportId}")).ShouldBe(HttpStatusCode.OK);
        (await Admin.Delete($"/api/Prizes/{prizeId}")).ShouldBe(HttpStatusCode.OK);
        (await Admin.Delete($"/api/Canvassers/{canvasserId}")).ShouldBe(HttpStatusCode.OK);
        (await Admin.Delete($"/api/Teams/{teamId}")).ShouldBe(HttpStatusCode.OK);
        (await Admin.Delete($"/api/Campaigns/{campaignId}")).ShouldBe(HttpStatusCode.OK);

        Assert.Equal(0, await Count("campaign", "campaign_id", campaignId));
        Assert.Equal(0, await Count("team", "campaign_id", campaignId));
        Assert.Equal(0, await Count("prize", "campaign_id", campaignId));
        Assert.Equal(0, await Count("canvasser", "team_id", teamId));
        Assert.Equal(0, await Count("daily_report", "canvasser_id", canvasserId));
        Assert.Equal(0, await Count("redemption", "canvasser_id", canvasserId));
    }

    [Fact]
    public async Task Campaña_solo_con_premios_o_solo_con_equipos_tampoco_se_borra()
    {
        var withPrize = await CreateCampaign();
        await CreatePrize(withPrize, price: 10);
        (await Admin.Delete($"/api/Campaigns/{withPrize}")).ShouldBe(HttpStatusCode.BadRequest);

        var withTeam = await CreateCampaign();
        await CreateTeam(withTeam);
        (await Admin.Delete($"/api/Campaigns/{withTeam}")).ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Colportor_con_reportes_no_se_borra_pero_se_puede_desactivar_y_conserva_su_saldo()
    {
        var (_, teamId, canvasserId) = await CreateScenario();
        await CreateReport(canvasserId, "2026-02-01", hours: 3);
        (await Admin.Delete($"/api/Canvassers/{canvasserId}")).ShouldBe(HttpStatusCode.BadRequest);

        var name = (await Account(canvasserId))["summary"]!["fullName"]!.GetValue<string>();
        (await Admin.Put($"/api/Canvassers/{canvasserId}", CanvasserBody(teamId, name, isActive: false))).ShouldBe(HttpStatusCode.OK);
        var summary = (await Account(canvasserId))["summary"]!;
        Assert.False(summary["isActive"]!.GetValue<bool>());
        Assert.Equal(30m, summary["balance"]!.GetValue<decimal>());
    }

    [Fact]
    public async Task No_se_borra_un_reporte_cuyos_billetes_ya_se_canjearon()
    {
        var (campaignId, _, canvasserId) = await CreateScenario();
        var small = await CreateReport(canvasserId, "2026-02-01", hours: 1);  // 10
        var big = await CreateReport(canvasserId, "2026-02-02", books: 4);    // 200
        var prizeId = await CreatePrize(campaignId, price: 150);
        (await PostRedemption(canvasserId, prizeId)).ShouldBe(HttpStatusCode.Created); // saldo 60

        // Quitar 200 dejaría el saldo en -140.
        (await Admin.Delete($"/api/DailyReports/{big}")).ShouldBe(HttpStatusCode.BadRequest).ShouldMention("saldo");
        Assert.Equal(60m, await Balance(canvasserId));

        // Quitar 10 lo deja en 50: permitido.
        (await Admin.Delete($"/api/DailyReports/{small}")).ShouldBe(HttpStatusCode.OK);
        Assert.Equal(50m, await Balance(canvasserId));
    }

    [Fact]
    public async Task No_se_edita_un_reporte_a_la_baja_si_el_saldo_quedaria_negativo()
    {
        var (campaignId, teamId, canvasserId) = await CreateScenario();
        var reportId = await CreateReport(canvasserId, "2026-02-01", books: 4); // 200
        var prizeId = await CreatePrize(campaignId, price: 150);
        (await PostRedemption(canvasserId, prizeId)).ShouldBe(HttpStatusCode.Created); // saldo 50

        (await Admin.Put($"/api/DailyReports/{reportId}", ReportBody(canvasserId, "2026-02-01", books: 1)))
            .ShouldBe(HttpStatusCode.BadRequest).ShouldMention("saldo"); // 50 < 150 canjeado
        (await Admin.Put($"/api/DailyReports/{reportId}", ReportBody(canvasserId, "2026-02-01", books: 3)))
            .ShouldBe(HttpStatusCode.OK); // 150: saldo 0, permitido

        // Pasar el reporte a otro colportor también le quita los billetes al dueño original.
        var otherId = await CreateCanvasser(teamId);
        (await Admin.Put($"/api/DailyReports/{reportId}", ReportBody(otherId, "2026-02-01", books: 3)))
            .ShouldBe(HttpStatusCode.BadRequest).ShouldMention("saldo");
        Assert.Equal(0m, await Balance(canvasserId));
    }

    [Fact]
    public async Task Borrar_registros_inexistentes_da_404()
    {
        foreach (var resource in new[] { "Campaigns", "Teams", "Canvassers", "DailyReports", "Prizes", "Redemptions" })
        {
            (await Admin.Delete($"/api/{resource}/999999")).ShouldBe(HttpStatusCode.NotFound);
        }
    }
}
