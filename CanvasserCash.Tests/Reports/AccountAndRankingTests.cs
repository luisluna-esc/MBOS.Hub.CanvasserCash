using System.Net;
using System.Text.Json.Nodes;
using ClosedXML.Excel;
using CanvasserCash.Tests.Infrastructure;

namespace CanvasserCash.Tests.Reports;

/// <summary>CU: hojas "Cuenta Individual" y "Ranking por Equipos", dashboard y descargas a Excel.</summary>
public class AccountAndRankingTests(ApiFactory factory) : ApiTestBase(factory)
{
    private const string XlsxType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    /// <summary>
    /// Campaña con dos equipos:
    ///   Equipo A: Ana (2 reportes: 215 + 80 = 295, canjea 100) y Beto (1 reporte: 60).
    ///   Equipo B: Carla (1 reporte: 800).
    /// Totales: ganado 1155, canjeado 100, saldo 1055.
    /// </summary>
    private async Task<(long CampaignId, long TeamA, long TeamB, long Ana, long Beto, long Carla)> Campaign()
    {
        var campaignId = await CreateCampaign();
        var teamA = await CreateTeam(campaignId, LeaderId);
        var teamB = await CreateTeam(campaignId);
        var ana = await CreateCanvasser(teamA);
        var beto = await CreateCanvasser(teamA);
        var carla = await CreateCanvasser(teamB);

        await CreateReport(ana, "2026-02-01", hours: 2, presentations: 3, books: 1, hasBonus: true); // 215
        await CreateReport(ana, "2026-02-02", hours: 8);                                             // 80
        await CreateReport(beto, "2026-02-01", presentations: 4);                                     // 60
        await CreateReport(carla, "2026-02-02", hours: 10, presentations: 30, books: 3, hasBonus: true); // 800

        var prizeId = await CreatePrize(campaignId, price: 100);
        (await PostRedemption(ana, prizeId)).ShouldBe(HttpStatusCode.Created);
        return (campaignId, teamA, teamB, ana, beto, carla);
    }

    private static JsonNode ById(JsonArray items, string key, long id) =>
        items.Single(i => i![key]!.GetValue<long>() == id)!;

    [Fact]
    public async Task Cuenta_individual_suma_ganado_canjeado_y_saldo()
    {
        var c = await Campaign();
        var accounts = (await Admin.Get($"/api/Accounts?campaignId={c.CampaignId}")).ShouldBe(HttpStatusCode.OK);
        var items = accounts.Data is JsonArray array ? array : accounts.Items;
        Assert.Equal(3, items.Count);

        var ana = ById(items, "canvasserId", c.Ana);
        Assert.Equal(10m, ana["totalHours"]!.GetValue<decimal>());
        Assert.Equal(3, ana["totalPresentations"]!.GetValue<int>());
        Assert.Equal(1, ana["totalBooks"]!.GetValue<int>());
        Assert.Equal(2, ana["reportCount"]!.GetValue<int>());
        Assert.Equal(1, ana["bonusCount"]!.GetValue<int>());
        Assert.Equal(295m, ana["totalEarned"]!.GetValue<decimal>());
        Assert.Equal(100m, ana["totalRedeemed"]!.GetValue<decimal>());
        Assert.Equal(195m, ana["balance"]!.GetValue<decimal>());

        var beto = ById(items, "canvasserId", c.Beto);
        Assert.Equal(60m, beto["balance"]!.GetValue<decimal>());
        Assert.Equal(0m, beto["totalRedeemed"]!.GetValue<decimal>());
    }

    [Fact]
    public async Task Colportor_sin_reportes_aparece_con_saldo_cero()
    {
        var (campaignId, teamId, _) = await CreateScenario();
        var idle = await CreateCanvasser(teamId);
        var accounts = await Admin.Get($"/api/Accounts?campaignId={campaignId}");
        var items = accounts.Data is JsonArray array ? array : accounts.Items;
        var row = ById(items, "canvasserId", idle);
        Assert.Equal(0m, row["totalEarned"]!.GetValue<decimal>());
        Assert.Equal(0m, row["balance"]!.GetValue<decimal>());
    }

    [Fact]
    public async Task Estado_de_cuenta_trae_resumen_reportes_y_canjes()
    {
        var c = await Campaign();
        var detail = await Account(c.Ana);
        Assert.Equal(195m, detail["summary"]!["balance"]!.GetValue<decimal>());
        Assert.Equal(2, detail["reports"]!.AsArray().Count);
        Assert.Single(detail["redemptions"]!.AsArray());
        (await Admin.Get("/api/Accounts/999999")).ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Ranking_ordena_equipos_y_cuadra_con_el_total_de_campaña()
    {
        var c = await Campaign();
        var ranking = (await Admin.Get($"/api/Accounts/ranking?campaignId={c.CampaignId}")).ShouldBe(HttpStatusCode.OK).Data.AsArray();
        Assert.Equal(2, ranking.Count);

        var first = ranking[0]!;
        Assert.Equal(c.TeamB, first["teamId"]!.GetValue<long>());
        Assert.Equal(1, first["position"]!.GetValue<int>());
        Assert.Equal(800m, first["totalEarned"]!.GetValue<decimal>());

        var second = ranking[1]!;
        Assert.Equal(c.TeamA, second["teamId"]!.GetValue<long>());
        Assert.Equal(2, second["position"]!.GetValue<int>());
        Assert.Equal(2, second["activeMembers"]!.GetValue<int>());
        Assert.Equal(355m, second["totalEarned"]!.GetValue<decimal>());
        Assert.Equal(100m, second["totalRedeemed"]!.GetValue<decimal>());
        Assert.Equal(255m, second["balance"]!.GetValue<decimal>());

        Assert.Equal(1155m, ranking.Sum(t => t!["totalEarned"]!.GetValue<decimal>()));
    }

    [Fact]
    public async Task Dashboard_resume_la_campaña()
    {
        var c = await Campaign();
        var dashboard = (await Admin.Get($"/api/Accounts/dashboard?campaignId={c.CampaignId}")).ShouldBe(HttpStatusCode.OK).Data;
        Assert.Equal(c.CampaignId, dashboard["campaignId"]!.GetValue<long>());
        Assert.Equal(3, dashboard["activeCanvassers"]!.GetValue<int>());
        Assert.Equal(4, dashboard["reportCount"]!.GetValue<int>());
        Assert.Equal(1155m, dashboard["totalEarned"]!.GetValue<decimal>());
        Assert.Equal(100m, dashboard["totalRedeemed"]!.GetValue<decimal>());
        Assert.Equal(1055m, dashboard["balance"]!.GetValue<decimal>());
        Assert.Equal(2, dashboard["teams"]!.AsArray().Count);
        Assert.Equal(c.Carla, dashboard["topCanvassers"]![0]!["canvasserId"]!.GetValue<long>());
    }

    [Fact]
    public async Task El_lider_ve_solo_las_cuentas_de_su_equipo_pero_el_ranking_completo()
    {
        var c = await Campaign();
        var accounts = (await Leader.Get($"/api/Accounts?campaignId={c.CampaignId}")).ShouldBe(HttpStatusCode.OK);
        var items = accounts.Data is JsonArray array ? array : accounts.Items;
        Assert.Equal([c.Ana, c.Beto], items.Select(i => i!["canvasserId"]!.GetValue<long>()).Order());

        (await Leader.Get($"/api/Accounts/{c.Carla}")).ShouldBe(HttpStatusCode.Forbidden);
        Assert.Equal(2, (await Leader.Get($"/api/Accounts/ranking?campaignId={c.CampaignId}")).Data.AsArray().Count);
    }

    [Fact]
    public async Task Excel_de_cuentas_tiene_las_columnas_y_los_montos_de_la_hoja()
    {
        var c = await Campaign();
        var file = (await Admin.Get($"/api/Accounts/excel?campaignId={c.CampaignId}")).ShouldBe(HttpStatusCode.OK);
        Assert.Equal(XlsxType, file.ContentType);

        using var workbook = new XLWorkbook(new MemoryStream(file.Raw));
        var sheet = workbook.Worksheets.First();
        var text = string.Join("|", sheet.CellsUsed().Select(cell => cell.GetFormattedString()));
        Assert.Contains("Saldo", text, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Canjeados", text, StringComparison.OrdinalIgnoreCase);
        // El saldo de Ana (195) y el de Carla (800) tienen que estar en la hoja.
        var numbers = sheet.CellsUsed().Where(cell => cell.DataType == XLDataType.Number).Select(cell => cell.GetValue<decimal>()).ToList();
        Assert.Contains(195m, numbers);
        Assert.Contains(800m, numbers);
    }

    [Fact]
    public async Task Excel_del_ranking_incluye_total_campaña()
    {
        var c = await Campaign();
        var file = (await Admin.Get($"/api/Accounts/ranking/excel?campaignId={c.CampaignId}")).ShouldBe(HttpStatusCode.OK);
        Assert.Equal(XlsxType, file.ContentType);

        using var workbook = new XLWorkbook(new MemoryStream(file.Raw));
        var sheet = workbook.Worksheets.First();
        var totalRow = sheet.CellsUsed().First(cell => cell.GetString().Contains("TOTAL CAMPAÑA", StringComparison.OrdinalIgnoreCase)).WorksheetRow();
        workbook.RecalculateAllFormulas();
        var totals = totalRow.CellsUsed().Where(cell => cell.HasFormula || cell.DataType == XLDataType.Number)
            .Select(cell => cell.GetValue<decimal>()).ToList();
        Assert.Contains(1155m, totals);
        Assert.Contains(1055m, totals);
    }

    [Fact]
    public async Task Sin_token_no_hay_reportes() =>
        (await Factory.Anonymous().Get("/api/Accounts")).ShouldBe(HttpStatusCode.Unauthorized);
}
