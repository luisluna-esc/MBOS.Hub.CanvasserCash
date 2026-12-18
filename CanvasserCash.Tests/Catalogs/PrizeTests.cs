using System.Net;
using CanvasserCash.Tests.Infrastructure;

namespace CanvasserCash.Tests.Catalogs;

/// <summary>CU: catálogo de la tienda de premios.</summary>
public class PrizeTests(ApiFactory factory) : ApiTestBase(factory)
{
    [Fact]
    public async Task Crud_completo_de_premio()
    {
        var campaignId = await CreateCampaign();
        var name = Unique("Mochila");
        var id = (await Admin.Post("/api/Prizes", PrizeBody(campaignId, name, 300, 5))).ShouldBe(HttpStatusCode.Created).Id;

        var prize = await GetPrize(campaignId, id);
        Assert.Equal(name, prize["name"]!.GetValue<string>());
        Assert.Equal(300m, prize["price"]!.GetValue<decimal>());
        Assert.Equal(5, prize["stock"]!.GetValue<int>());

        // Sin límite de stock (null) y desactivado.
        (await Admin.Put($"/api/Prizes/{id}", PrizeBody(campaignId, name, 250, null, isActive: false))).ShouldBe(HttpStatusCode.OK);
        prize = await GetPrize(campaignId, id);
        Assert.Equal(250m, prize["price"]!.GetValue<decimal>());
        Assert.Null(prize["stock"]);
        Assert.False(prize["isActive"]!.GetValue<bool>());
        Assert.Single((await Admin.Get($"/api/Prizes?campaignId={campaignId}&isActive=false")).Items);

        (await Admin.Delete($"/api/Prizes/{id}")).ShouldBe(HttpStatusCode.OK);
        Assert.Empty((await Admin.Get($"/api/Prizes?campaignId={campaignId}")).Items);
        (await Admin.Delete($"/api/Prizes/{id}")).ShouldBe(HttpStatusCode.NotFound);
    }

    [Theory]
    [InlineData("", 100, 1)]
    [InlineData("Precio cero", 0, 1)]
    [InlineData("Precio negativo", -5, 1)]
    [InlineData("Stock negativo", 100, -1)]
    public async Task Rechaza_premio_invalido(string name, decimal price, int stock)
    {
        var campaignId = await CreateCampaign();
        (await Admin.Post("/api/Prizes", PrizeBody(campaignId, name, price, stock))).ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Rechaza_premio_de_campaña_inexistente() =>
        (await Admin.Post("/api/Prizes", PrizeBody(999999, Unique("Huérfano"), 100, 1))).ShouldBe(HttpStatusCode.BadRequest);

    [Fact]
    public async Task El_lider_ve_el_catalogo_pero_no_lo_modifica()
    {
        var campaignId = await CreateCampaign();
        var id = await CreatePrize(campaignId, 100);
        (await Leader.Get($"/api/Prizes?campaignId={campaignId}")).ShouldBe(HttpStatusCode.OK);
        (await Leader.Post("/api/Prizes", PrizeBody(campaignId, Unique("Del líder"), 100, 1))).ShouldBe(HttpStatusCode.Forbidden);
        (await Leader.Put($"/api/Prizes/{id}", PrizeBody(campaignId, "Cambiado", 1, 1))).ShouldBe(HttpStatusCode.Forbidden);
        (await Leader.Delete($"/api/Prizes/{id}")).ShouldBe(HttpStatusCode.Forbidden);
    }
}
