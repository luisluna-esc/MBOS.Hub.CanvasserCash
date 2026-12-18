using System.Net;
using CanvasserCash.Tests.Infrastructure;

namespace CanvasserCash.Tests.Operations;

/// <summary>CU: canjear ColporCash por premios de la tienda (columna "Canjeados" de la cuenta individual).</summary>
public class RedemptionTests(ApiFactory factory) : ApiTestBase(factory)
{
    [Fact]
    public async Task Canjear_descuenta_saldo_y_stock_y_anular_los_devuelve()
    {
        var (campaignId, _, canvasserId) = await CreateScenario();
        await CreateReport(canvasserId, "2026-02-01", hours: 10, presentations: 30, books: 3, hasBonus: true); // 800
        var prizeId = await CreatePrize(campaignId, price: 150, stock: 5);

        var redemption = (await PostRedemption(canvasserId, prizeId, quantity: 2)).ShouldBe(HttpStatusCode.Created);
        redemption.ShouldMention("500"); // saldo restante en el mensaje

        var account = await Account(canvasserId);
        Assert.Equal(800m, account["summary"]!["totalEarned"]!.GetValue<decimal>());
        Assert.Equal(300m, account["summary"]!["totalRedeemed"]!.GetValue<decimal>());
        Assert.Equal(500m, account["summary"]!["balance"]!.GetValue<decimal>());
        Assert.Equal(3, (await GetPrize(campaignId, prizeId))["stock"]!.GetValue<int>());

        var row = (await Admin.Get($"/api/Redemptions?canvasserId={canvasserId}")).ShouldBe(HttpStatusCode.OK).Items.Single()!;
        Assert.Equal(150m, row["unitPrice"]!.GetValue<decimal>());
        Assert.Equal(300m, row["total"]!.GetValue<decimal>());

        (await Admin.Delete($"/api/Redemptions/{redemption.Id}")).ShouldBe(HttpStatusCode.OK);
        Assert.Equal(800m, await Balance(canvasserId));
        Assert.Equal(5, (await GetPrize(campaignId, prizeId))["stock"]!.GetValue<int>());
        (await Admin.Delete($"/api/Redemptions/{redemption.Id}")).ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task El_precio_queda_congelado_aunque_el_premio_cambie_despues()
    {
        var (campaignId, _, canvasserId) = await CreateScenario();
        await CreateReport(canvasserId, "2026-02-01", books: 10); // 500
        var prizeId = await CreatePrize(campaignId, price: 100);
        (await PostRedemption(canvasserId, prizeId)).ShouldBe(HttpStatusCode.Created);

        var prize = await GetPrize(campaignId, prizeId);
        (await Admin.Put($"/api/Prizes/{prizeId}", PrizeBody(campaignId, prize["name"]!.GetValue<string>(), 400, null)))
            .ShouldBe(HttpStatusCode.OK);
        Assert.Equal(400m, await Balance(canvasserId));
    }

    [Fact]
    public async Task Se_puede_canjear_justo_todo_el_saldo_pero_no_un_peso_mas()
    {
        var (campaignId, _, canvasserId) = await CreateScenario();
        await CreateReport(canvasserId, "2026-02-01", books: 2); // 100
        var exact = await CreatePrize(campaignId, price: 100);
        var cheap = await CreatePrize(campaignId, price: 1);

        (await PostRedemption(canvasserId, exact)).ShouldBe(HttpStatusCode.Created);
        Assert.Equal(0m, await Balance(canvasserId));
        (await PostRedemption(canvasserId, cheap)).ShouldBe(HttpStatusCode.BadRequest).ShouldMention("Saldo insuficiente");
    }

    [Fact]
    public async Task Rechaza_canje_sin_saldo_suficiente()
    {
        var (campaignId, _, canvasserId) = await CreateScenario();
        await CreateReport(canvasserId, "2026-02-01", hours: 2); // 20
        var prizeId = await CreatePrize(campaignId, price: 15, stock: 10);
        (await PostRedemption(canvasserId, prizeId, quantity: 2)).ShouldBe(HttpStatusCode.BadRequest).ShouldMention("Saldo insuficiente");
        Assert.Equal(10, (await GetPrize(campaignId, prizeId))["stock"]!.GetValue<int>());
        Assert.Equal(20m, await Balance(canvasserId));
    }

    [Fact]
    public async Task Rechaza_canje_que_supera_el_stock_y_premio_sin_limite_no_toca_el_stock()
    {
        var (campaignId, _, canvasserId) = await CreateScenario();
        await CreateReport(canvasserId, "2026-02-01", books: 20); // 1000
        var limited = await CreatePrize(campaignId, price: 10, stock: 2);
        var unlimited = await CreatePrize(campaignId, price: 10, stock: null);

        (await PostRedemption(canvasserId, limited, quantity: 3)).ShouldBe(HttpStatusCode.BadRequest).ShouldMention("Solo quedan 2");
        (await PostRedemption(canvasserId, limited, quantity: 2)).ShouldBe(HttpStatusCode.Created);
        Assert.Equal(0, (await GetPrize(campaignId, limited))["stock"]!.GetValue<int>());
        (await PostRedemption(canvasserId, limited)).ShouldBe(HttpStatusCode.BadRequest);

        (await PostRedemption(canvasserId, unlimited, quantity: 50)).ShouldBe(HttpStatusCode.Created);
        Assert.Null((await GetPrize(campaignId, unlimited))["stock"]);
    }

    [Fact]
    public async Task Rechaza_premio_inactivo_de_otra_campaña_o_inexistente()
    {
        var (campaignId, _, canvasserId) = await CreateScenario();
        await CreateReport(canvasserId, "2026-02-01", books: 20);
        var inactive = await CreatePrize(campaignId, price: 10, isActive: false);
        var foreign = await CreatePrize(await CreateCampaign(), price: 10);

        (await PostRedemption(canvasserId, inactive)).ShouldBe(HttpStatusCode.BadRequest).ShouldMention("no está disponible");
        (await PostRedemption(canvasserId, foreign)).ShouldBe(HttpStatusCode.BadRequest).ShouldMention("no pertenece");
        (await PostRedemption(canvasserId, 999999)).ShouldBe(HttpStatusCode.BadRequest);
        (await PostRedemption(999999, foreign)).ShouldBe(HttpStatusCode.BadRequest);
        (await PostRedemption(canvasserId, foreign, quantity: 0)).ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Solo_el_administrador_registra_y_anula_canjes()
    {
        var (campaignId, _, canvasserId) = await CreateScenario(leaderTeam: true);
        await CreateReport(canvasserId, "2026-02-01", books: 4);
        var prizeId = await CreatePrize(campaignId, price: 10);

        (await PostRedemption(canvasserId, prizeId, client: Leader)).ShouldBe(HttpStatusCode.Forbidden);
        var id = (await PostRedemption(canvasserId, prizeId)).ShouldBe(HttpStatusCode.Created).Id;
        (await Leader.Delete($"/api/Redemptions/{id}")).ShouldBe(HttpStatusCode.Forbidden);

        // El líder sí puede ver los canjes de su equipo.
        Assert.Single((await Leader.Get($"/api/Redemptions?canvasserId={canvasserId}")).ShouldBe(HttpStatusCode.OK).Items);
        // M-BOS también es administrador.
        (await PostRedemption(canvasserId, prizeId, client: Mbos)).ShouldBe(HttpStatusCode.Created);
    }
}
