using System.Net;
using CanvasserCash.Tests.Infrastructure;

namespace CanvasserCash.Tests.Operations;

/// <summary>CU: registrar el reporte diario (hoja "Reportes Diarios").</summary>
public class DailyReportTests(ApiFactory factory) : ApiTestBase(factory)
{
    [Theory]
    // horas, presentaciones, libros, bono → billetes (10/h, 15/pres, 50/libro, 100 bono)
    [InlineData(2, 3, 1, true, 215)]
    [InlineData(8, 0, 0, false, 80)]
    [InlineData(0, 4, 0, false, 60)]
    [InlineData(0, 0, 2, false, 100)]
    [InlineData(1.5, 0, 0, false, 15)]
    [InlineData(10, 30, 3, true, 800)]
    public async Task Calcula_los_billetes_con_la_formula_del_excel(decimal hours, int presentations, int books, bool bonus, decimal expected)
    {
        var (_, _, canvasserId) = await CreateScenario();
        var result = (await PostReport(canvasserId, "2026-02-01", hours, presentations, books, bonus)).ShouldBe(HttpStatusCode.Created);
        var report = await GetReport(canvasserId, result.Id);
        Assert.Equal(expected, report["earnedCash"]!.GetValue<decimal>());
        Assert.Equal(bonus, report["hasBonus"]!.GetValue<bool>());
    }

    [Fact]
    public async Task El_servidor_ignora_los_billetes_que_manda_el_cliente()
    {
        var (_, _, canvasserId) = await CreateScenario();
        var body = new { canvasserId, reportDate = "2026-02-01", hours = 1, presentations = 0, books = 0, hasBonus = false, earnedCash = 99999 };
        var id = (await Admin.Post("/api/DailyReports", body)).ShouldBe(HttpStatusCode.Created).Id;
        Assert.Equal(10m, (await GetReport(canvasserId, id))["earnedCash"]!.GetValue<decimal>());
    }

    [Fact]
    public async Task Editar_un_reporte_recalcula_y_puede_mantener_su_fecha()
    {
        var (_, _, canvasserId) = await CreateScenario();
        var id = await CreateReport(canvasserId, "2026-02-01", hours: 2);
        (await Admin.Put($"/api/DailyReports/{id}", ReportBody(canvasserId, "2026-02-01", 3, 2, 1, true, "corregido")))
            .ShouldBe(HttpStatusCode.OK);

        var report = await GetReport(canvasserId, id);
        Assert.Equal(210m, report["earnedCash"]!.GetValue<decimal>()); // 30 + 30 + 50 + 100
        Assert.Equal("corregido", report["notes"]!.GetValue<string>());
    }

    [Fact]
    public async Task Borrar_un_reporte_lo_quita_del_saldo()
    {
        var (_, _, canvasserId) = await CreateScenario();
        var keep = await CreateReport(canvasserId, "2026-02-01", hours: 1);
        var remove = await CreateReport(canvasserId, "2026-02-02", hours: 5);
        Assert.Equal(60m, await Balance(canvasserId));

        (await Admin.Delete($"/api/DailyReports/{remove}")).ShouldBe(HttpStatusCode.OK);
        Assert.Equal(10m, await Balance(canvasserId));
        (await Admin.Delete($"/api/DailyReports/{remove}")).ShouldBe(HttpStatusCode.NotFound);
        Assert.NotNull(await GetReport(canvasserId, keep));
    }

    [Fact]
    public async Task Rechaza_dos_reportes_del_mismo_colportor_el_mismo_dia()
    {
        var (_, _, canvasserId) = await CreateScenario();
        await CreateReport(canvasserId, "2026-02-01", hours: 1);
        (await PostReport(canvasserId, "2026-02-01", hours: 2)).ShouldBe(HttpStatusCode.BadRequest).ShouldMention("ya tiene un reporte");

        // Tampoco moviendo otro reporte a esa fecha.
        var other = await CreateReport(canvasserId, "2026-02-02", hours: 1);
        (await Admin.Put($"/api/DailyReports/{other}", ReportBody(canvasserId, "2026-02-01", hours: 1))).ShouldBe(HttpStatusCode.BadRequest);
    }

    [Theory]
    [InlineData(0, 0, 0, "al menos")]
    [InlineData(25, 0, 0, "24")]
    [InlineData(-1, 1, 0, "24")]
    [InlineData(1, -1, 0, "negativ")]
    [InlineData(1, 0, -1, "negativ")]
    public async Task Rechaza_reporte_con_cantidades_invalidas(decimal hours, int presentations, int books, string expected)
    {
        var (_, _, canvasserId) = await CreateScenario();
        (await PostReport(canvasserId, "2026-02-01", hours, presentations, books)).ShouldBe(HttpStatusCode.BadRequest).ShouldMention(expected);
    }

    [Fact]
    public async Task Rechaza_fechas_fuera_de_la_campaña()
    {
        var campaignId = await CreateCampaign("2026-03-01", "2026-03-31");
        var canvasserId = await CreateCanvasser(await CreateTeam(campaignId));
        (await PostReport(canvasserId, "2026-02-28", hours: 1)).ShouldBe(HttpStatusCode.BadRequest).ShouldMention("fuera del periodo");
        (await PostReport(canvasserId, "2026-04-01", hours: 1)).ShouldBe(HttpStatusCode.BadRequest).ShouldMention("fuera del periodo");
        (await PostReport(canvasserId, "2026-03-01", hours: 1)).ShouldBe(HttpStatusCode.Created);
        (await PostReport(canvasserId, "2026-03-31", hours: 1)).ShouldBe(HttpStatusCode.Created);
    }

    [Fact]
    public async Task Rechaza_reportes_en_una_campaña_cerrada()
    {
        var campaignId = await CreateCampaign(isActive: false);
        var canvasserId = await CreateCanvasser(await CreateTeam(campaignId));
        (await PostReport(canvasserId, "2026-02-01", hours: 1)).ShouldBe(HttpStatusCode.BadRequest).ShouldMention("cerrada");
    }

    [Fact]
    public async Task Rechaza_reporte_de_colportor_inexistente() =>
        (await PostReport(999999, "2026-02-01", hours: 1)).ShouldBe(HttpStatusCode.BadRequest);

    [Fact]
    public async Task El_lider_solo_reporta_y_ve_a_su_equipo()
    {
        var campaignId = await CreateCampaign();
        var ownCanvasser = await CreateCanvasser(await CreateTeam(campaignId, LeaderId));
        var otherCanvasser = await CreateCanvasser(await CreateTeam(campaignId));
        var otherReport = await CreateReport(otherCanvasser, "2026-02-01", hours: 1);

        var ownReport = await CreateReport(ownCanvasser, "2026-02-01", hours: 2, client: Leader);
        (await Leader.Put($"/api/DailyReports/{ownReport}", ReportBody(ownCanvasser, "2026-02-01", hours: 3))).ShouldBe(HttpStatusCode.OK);

        (await PostReport(otherCanvasser, "2026-02-02", hours: 1, client: Leader)).ShouldBe(HttpStatusCode.Forbidden);
        (await Leader.Put($"/api/DailyReports/{otherReport}", ReportBody(otherCanvasser, "2026-02-01", hours: 9))).ShouldBe(HttpStatusCode.Forbidden);
        (await Leader.Delete($"/api/DailyReports/{otherReport}")).ShouldBe(HttpStatusCode.Forbidden);
        // Tampoco puede tomar un reporte ajeno y asignárselo a su colportor.
        (await Leader.Put($"/api/DailyReports/{otherReport}", ReportBody(ownCanvasser, "2026-02-05", hours: 9))).ShouldBe(HttpStatusCode.Forbidden);

        var visible = (await Leader.Get($"/api/DailyReports?campaignId={campaignId}")).ShouldBe(HttpStatusCode.OK).Items;
        Assert.Equal([ownReport], visible.Select(r => r!["dailyReportId"]!.GetValue<long>()));

        (await Leader.Delete($"/api/DailyReports/{ownReport}")).ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Filtra_por_fechas_colportor_y_busqueda_y_pagina()
    {
        var (campaignId, teamId, canvasserId) = await CreateScenario();
        var otherId = await CreateCanvasser(teamId);
        for (var day = 1; day <= 5; day++) await CreateReport(canvasserId, $"2026-02-0{day}", hours: day);
        await CreateReport(otherId, "2026-02-03", hours: 1);

        var range = await Admin.Get($"/api/DailyReports?campaignId={campaignId}&dateFrom=2026-02-02&dateTo=2026-02-04");
        Assert.Equal(4, range.TotalRecords);

        var byCanvasser = await Admin.Get($"/api/DailyReports?canvasserId={canvasserId}&pageSize=2&pageNumber=2");
        Assert.Equal(5, byCanvasser.TotalRecords);
        Assert.Equal(2, byCanvasser.Items.Count);
        // Orden: más recientes primero → la página 2 trae el 3 y el 2 de febrero.
        Assert.Equal(["2026-02-03", "2026-02-02"], byCanvasser.Items.Select(r => r!["reportDate"]!.GetValue<string>()));

        var account = await Account(otherId);
        var search = await Admin.Get($"/api/DailyReports?campaignId={campaignId}&searchCriteria={Uri.EscapeDataString(account["summary"]!["fullName"]!.GetValue<string>())}");
        Assert.Equal(1, search.TotalRecords);
    }
}
