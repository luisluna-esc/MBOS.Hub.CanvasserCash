using System.Net;
using CanvasserCash.Tests.Infrastructure;

namespace CanvasserCash.Tests.Catalogs;

/// <summary>CU: configurar campañas (hoja "Configuracion" del Excel).</summary>
public class CampaignTests(ApiFactory factory) : ApiTestBase(factory)
{
    [Fact]
    public async Task Crud_completo_de_campaña()
    {
        var name = Unique("Campaña CRUD");
        var id = (await Admin.Post("/api/Campaigns", CampaignBody(name))).ShouldBe(HttpStatusCode.Created).Id;

        var created = (await Admin.Get($"/api/Campaigns/{id}")).ShouldBe(HttpStatusCode.OK).Data;
        Assert.Equal(name, created["name"]!.GetValue<string>());
        Assert.Equal(HourValue, created["hourValue"]!.GetValue<decimal>());
        Assert.Equal(PresentationValue, created["presentationValue"]!.GetValue<decimal>());
        Assert.Equal(BookValue, created["bookValue"]!.GetValue<decimal>());
        Assert.Equal(BonusValue, created["bonusValue"]!.GetValue<decimal>());
        Assert.Equal("2026-01-01", created["startDate"]!.GetValue<string>());

        var list = (await Admin.Get($"/api/Campaigns?searchCriteria={Uri.EscapeDataString(name)}")).ShouldBe(HttpStatusCode.OK);
        Assert.Single(list.Items);

        var renamed = name + " editada";
        (await Admin.Put($"/api/Campaigns/{id}", CampaignBody(renamed, isActive: false))).ShouldBe(HttpStatusCode.OK);
        var updated = (await Admin.Get($"/api/Campaigns/{id}")).Data;
        Assert.Equal(renamed, updated["name"]!.GetValue<string>());
        Assert.False(updated["isActive"]!.GetValue<bool>());

        var inactive = await Admin.Get($"/api/Campaigns?isActive=false&searchCriteria={Uri.EscapeDataString(renamed)}");
        Assert.Single(inactive.Items);

        (await Admin.Delete($"/api/Campaigns/{id}")).ShouldBe(HttpStatusCode.OK);
        (await Admin.Get($"/api/Campaigns/{id}")).ShouldBe(HttpStatusCode.NotFound);
        (await Admin.Delete($"/api/Campaigns/{id}")).ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Nombre_con_acentos_y_eñes_se_guarda_tal_cual()
    {
        var name = Unique("Campaña Señor Ñandú");
        var id = (await Admin.Post("/api/Campaigns", CampaignBody(name))).ShouldBe(HttpStatusCode.Created).Id;
        Assert.Equal(name, (await Admin.Get($"/api/Campaigns/{id}")).Data["name"]!.GetValue<string>());
    }

    [Fact]
    public async Task Campaña_sin_fecha_de_fin_es_valida() =>
        (await Admin.Post("/api/Campaigns", CampaignBody(Unique("Campaña abierta"), end: null))).ShouldBe(HttpStatusCode.Created);

    [Theory]
    [InlineData("", "2026-01-01", "2026-12-31", 10, "nombre")]
    [InlineData("Fechas invertidas", "2026-12-31", "2026-01-01", 10, "fecha")]
    [InlineData("Valor negativo", "2026-01-01", "2026-12-31", -1, "negativo")]
    public async Task Rechaza_campaña_invalida(string name, string start, string end, decimal hourValue, string expected)
    {
        var result = await Admin.Post("/api/Campaigns", CampaignBody(name, start, end, hour: hourValue));
        result.ShouldBe(HttpStatusCode.BadRequest).ShouldMention(expected);
    }

    [Fact]
    public async Task Editar_o_borrar_una_campaña_inexistente_da_404()
    {
        (await Admin.Put("/api/Campaigns/999999", CampaignBody("No existe"))).ShouldBe(HttpStatusCode.NotFound);
        (await Admin.Delete("/api/Campaigns/999999")).ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task El_lider_ve_campañas_pero_no_puede_modificarlas()
    {
        var id = await CreateCampaign();
        (await Leader.Get("/api/Campaigns")).ShouldBe(HttpStatusCode.OK);
        (await Leader.Post("/api/Campaigns", CampaignBody(Unique("Del líder")))).ShouldBe(HttpStatusCode.Forbidden);
        (await Leader.Put($"/api/Campaigns/{id}", CampaignBody("Cambiada por el líder"))).ShouldBe(HttpStatusCode.Forbidden);
        (await Leader.Delete($"/api/Campaigns/{id}")).ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Cambiar_los_valores_recalcula_todos_los_reportes_de_la_campaña()
    {
        var (campaignId, _, canvasserId) = await CreateScenario();
        var reportId = await CreateReport(canvasserId, "2026-02-01", hours: 2, presentations: 3, books: 1, hasBonus: true);
        Assert.Equal(215m, (await GetReport(canvasserId, reportId))["earnedCash"]!.GetValue<decimal>());

        var campaign = (await Admin.Get($"/api/Campaigns/{campaignId}")).Data;
        var body = CampaignBody(campaign["name"]!.GetValue<string>(), hour: 20, presentation: 5, book: 30, bonus: 50);
        (await Admin.Put($"/api/Campaigns/{campaignId}", body)).ShouldBe(HttpStatusCode.OK);

        // 2×20 + 3×5 + 1×30 + 50 = 135
        Assert.Equal(135m, (await GetReport(canvasserId, reportId))["earnedCash"]!.GetValue<decimal>());
        Assert.Equal(135m, await Balance(canvasserId));
    }
}
