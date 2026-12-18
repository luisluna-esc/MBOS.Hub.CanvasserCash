using System.Net;
using System.Text.Json.Nodes;

namespace CanvasserCash.Tests.Infrastructure;

/// <summary>
/// Base de las pruebas de casos de uso: da los clientes por rol y atajos para armar el escenario
/// (campaña → equipo → colportor → reportes → premios → canjes). Cada prueba crea sus propios datos
/// con nombres únicos, así no dependen del orden ni unas de otras.
/// </summary>
[Collection(ApiCollection.Name)]
public abstract class ApiTestBase(ApiFactory factory) : IAsyncLifetime
{
    /// <summary>Valores de la hoja "Configuracion" del Excel.</summary>
    public const decimal HourValue = 10, PresentationValue = 15, BookValue = 50, BonusValue = 100;

    protected ApiFactory Factory { get; } = factory;
    protected ApiClient Admin { get; private set; } = null!;
    protected ApiClient Leader { get; private set; } = null!;
    protected ApiClient Mbos { get; private set; } = null!;
    protected long LeaderId { get; private set; }

    public async Task InitializeAsync()
    {
        Admin = await Factory.As(ApiFactory.AdminUser);
        Leader = await Factory.As(ApiFactory.LeaderUser);
        Mbos = await Factory.As(ApiFactory.MbosUser);
        LeaderId = await Factory.UserId(ApiFactory.LeaderUser);
    }

    public Task DisposeAsync() => Task.CompletedTask;

    protected static string Unique(string prefix) => $"{prefix} {Guid.NewGuid().ToString("N")[..8]}";

    // ---------- Campañas ----------

    protected static object CampaignBody(string name, string start = "2026-01-01", string? end = "2026-12-31",
        bool isActive = true, decimal hour = HourValue, decimal presentation = PresentationValue,
        decimal book = BookValue, decimal bonus = BonusValue) => new
    {
        name,
        startDate = start,
        endDate = end,
        hourValue = hour,
        presentationValue = presentation,
        bookValue = book,
        bonusValue = bonus,
        bonusGoal = "30 Presentaciones/10 horas de trabajo",
        isActive,
    };

    protected async Task<long> CreateCampaign(string start = "2026-01-01", string? end = "2026-12-31", bool isActive = true) =>
        (await Admin.Post("/api/Campaigns", CampaignBody(Unique("Campaña"), start, end, isActive)))
        .ShouldBe(HttpStatusCode.Created).Id;

    // ---------- Equipos y colportores ----------

    protected static object TeamBody(long campaignId, string name, long? leaderUserId = null, bool isActive = true) =>
        TeamBody(campaignId, name, leaderUserId is null ? [] : [leaderUserId.Value], isActive);

    protected static object TeamBody(long campaignId, string name, long[] leaderUserIds, bool isActive = true) =>
        new { campaignId, name, leaderUserIds, isActive };

    protected async Task<long> CreateTeam(long campaignId, long? leaderUserId = null) =>
        (await Admin.Post("/api/Teams", TeamBody(campaignId, Unique("Equipo"), leaderUserId)))
        .ShouldBe(HttpStatusCode.Created).Id;

    protected static object CanvasserBody(long teamId, string fullName, bool isActive = true) =>
        new { teamId, fullName, documentNumber = "1234567", phone = "70000000", isActive };

    protected async Task<long> CreateCanvasser(long teamId, ApiClient? client = null) =>
        (await (client ?? Admin).Post("/api/Canvassers", CanvasserBody(teamId, Unique("Colportor"))))
        .ShouldBe(HttpStatusCode.Created).Id;

    // ---------- Reportes diarios ----------

    protected static object ReportBody(long canvasserId, string date, decimal hours = 0, int presentations = 0,
        int books = 0, bool hasBonus = false, string? notes = null) =>
        new { canvasserId, reportDate = date, hours, presentations, books, hasBonus, notes };

    protected Task<ApiResult> PostReport(long canvasserId, string date, decimal hours = 0, int presentations = 0,
        int books = 0, bool hasBonus = false, ApiClient? client = null) =>
        (client ?? Admin).Post("/api/DailyReports", ReportBody(canvasserId, date, hours, presentations, books, hasBonus));

    protected async Task<long> CreateReport(long canvasserId, string date, decimal hours = 0, int presentations = 0,
        int books = 0, bool hasBonus = false, ApiClient? client = null) =>
        (await PostReport(canvasserId, date, hours, presentations, books, hasBonus, client))
        .ShouldBe(HttpStatusCode.Created).Id;

    protected async Task<JsonNode> GetReport(long canvasserId, long reportId)
    {
        var list = (await Admin.Get($"/api/DailyReports?canvasserId={canvasserId}&pageSize=100")).ShouldBe(HttpStatusCode.OK);
        return list.Items.Single(r => r!["dailyReportId"]!.GetValue<long>() == reportId)!;
    }

    // ---------- Tienda ----------

    protected static object PrizeBody(long campaignId, string name, decimal price, int? stock, bool isActive = true) =>
        new { campaignId, name, description = "Premio de prueba", price, stock, isActive };

    protected async Task<long> CreatePrize(long campaignId, decimal price, int? stock = null, bool isActive = true) =>
        (await Admin.Post("/api/Prizes", PrizeBody(campaignId, Unique("Premio"), price, stock, isActive)))
        .ShouldBe(HttpStatusCode.Created).Id;

    protected async Task<JsonNode> GetPrize(long campaignId, long prizeId)
    {
        var list = (await Admin.Get($"/api/Prizes?campaignId={campaignId}&pageSize=100")).ShouldBe(HttpStatusCode.OK);
        return list.Items.Single(p => p!["prizeId"]!.GetValue<long>() == prizeId)!;
    }

    protected static object RedemptionBody(long canvasserId, long prizeId, int quantity, string date = "2026-03-01") =>
        new { canvasserId, prizeId, quantity, redemptionDate = date, notes = "Canje de prueba" };

    protected Task<ApiResult> PostRedemption(long canvasserId, long prizeId, int quantity = 1, ApiClient? client = null) =>
        (client ?? Admin).Post("/api/Redemptions", RedemptionBody(canvasserId, prizeId, quantity));

    // ---------- Cuenta individual ----------

    protected async Task<JsonNode> Account(long canvasserId, ApiClient? client = null) =>
        (await (client ?? Admin).Get($"/api/Accounts/{canvasserId}")).ShouldBe(HttpStatusCode.OK).Data;

    protected async Task<decimal> Balance(long canvasserId) =>
        (await Account(canvasserId))["summary"]!["balance"]!.GetValue<decimal>();

    /// <summary>Campaña activa con un equipo (opcionalmente del líder) y un colportor listo para reportar.</summary>
    protected async Task<(long CampaignId, long TeamId, long CanvasserId)> CreateScenario(bool leaderTeam = false)
    {
        var campaignId = await CreateCampaign();
        var teamId = await CreateTeam(campaignId, leaderTeam ? LeaderId : null);
        var canvasserId = await CreateCanvasser(teamId);
        return (campaignId, teamId, canvasserId);
    }
}
