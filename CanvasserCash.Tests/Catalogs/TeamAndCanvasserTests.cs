using System.Net;
using CanvasserCash.Tests.Infrastructure;

namespace CanvasserCash.Tests.Catalogs;

/// <summary>CU: equipos con su líder, y los colportores de cada equipo.</summary>
public class TeamAndCanvasserTests(ApiFactory factory) : ApiTestBase(factory)
{
    [Fact]
    public async Task Crud_completo_de_equipo()
    {
        var campaignId = await CreateCampaign();
        var name = Unique("Pathfinders");
        var id = (await Admin.Post("/api/Teams", TeamBody(campaignId, name, LeaderId))).ShouldBe(HttpStatusCode.Created).Id;

        var team = (await Admin.Get($"/api/Teams?campaignId={campaignId}")).ShouldBe(HttpStatusCode.OK).Items.Single()!;
        Assert.Equal(name, team["name"]!.GetValue<string>());
        Assert.Equal([LeaderId], team["leaderUserIds"]!.AsArray().Select(x => x!.GetValue<long>()));
        Assert.False(string.IsNullOrWhiteSpace(team["leaderNames"]?.GetValue<string>()));
        Assert.Equal(0, team["canvasserCount"]!.GetValue<int>());

        (await Admin.Put($"/api/Teams/{id}", TeamBody(campaignId, name + " B", Array.Empty<long>(), isActive: false))).ShouldBe(HttpStatusCode.OK);
        team = (await Admin.Get($"/api/Teams?campaignId={campaignId}")).Items.Single()!;
        Assert.Equal(name + " B", team["name"]!.GetValue<string>());
        Assert.Empty(team["leaderUserIds"]!.AsArray());
        Assert.Null(team["leaderNames"]);
        Assert.False(team["isActive"]!.GetValue<bool>());

        (await Admin.Delete($"/api/Teams/{id}")).ShouldBe(HttpStatusCode.OK);
        Assert.Empty((await Admin.Get($"/api/Teams?campaignId={campaignId}")).Items);
        (await Admin.Delete($"/api/Teams/{id}")).ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Rechaza_equipo_duplicado_en_la_misma_campaña_pero_no_en_otra()
    {
        var campaignId = await CreateCampaign();
        var otherCampaignId = await CreateCampaign();
        var name = Unique("Gedeones");
        (await Admin.Post("/api/Teams", TeamBody(campaignId, name))).ShouldBe(HttpStatusCode.Created);
        (await Admin.Post("/api/Teams", TeamBody(campaignId, name.ToUpper()))).ShouldBe(HttpStatusCode.BadRequest).ShouldMention("Ya existe");
        (await Admin.Post("/api/Teams", TeamBody(otherCampaignId, name))).ShouldBe(HttpStatusCode.Created);
    }

    [Fact]
    public async Task Rechaza_equipo_con_campaña_o_lider_inexistente()
    {
        var campaignId = await CreateCampaign();
        (await Admin.Post("/api/Teams", TeamBody(999999, Unique("Sin campaña")))).ShouldBe(HttpStatusCode.BadRequest);
        (await Admin.Post("/api/Teams", TeamBody(campaignId, Unique("Sin líder"), 999999))).ShouldBe(HttpStatusCode.BadRequest);
        (await Admin.Post("/api/Teams", TeamBody(campaignId, ""))).ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task El_lider_no_puede_crear_editar_ni_borrar_equipos()
    {
        var campaignId = await CreateCampaign();
        var teamId = await CreateTeam(campaignId, LeaderId);
        (await Leader.Post("/api/Teams", TeamBody(campaignId, Unique("Del líder")))).ShouldBe(HttpStatusCode.Forbidden);
        (await Leader.Put($"/api/Teams/{teamId}", TeamBody(campaignId, "Cambiado"))).ShouldBe(HttpStatusCode.Forbidden);
        (await Leader.Delete($"/api/Teams/{teamId}")).ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Crud_completo_de_colportor()
    {
        var campaignId = await CreateCampaign();
        var teamId = await CreateTeam(campaignId);
        var otherTeamId = await CreateTeam(campaignId);
        var name = Unique("Juan Pérez");
        var id = (await Admin.Post("/api/Canvassers", CanvasserBody(teamId, name))).ShouldBe(HttpStatusCode.Created).Id;

        var canvasser = (await Admin.Get($"/api/Canvassers?teamId={teamId}")).ShouldBe(HttpStatusCode.OK).Items.Single()!;
        Assert.Equal(name, canvasser["fullName"]!.GetValue<string>());
        Assert.Equal(campaignId, canvasser["campaignId"]!.GetValue<long>());

        // Pasarlo a otro equipo y desactivarlo.
        (await Admin.Put($"/api/Canvassers/{id}", CanvasserBody(otherTeamId, name, isActive: false))).ShouldBe(HttpStatusCode.OK);
        Assert.Empty((await Admin.Get($"/api/Canvassers?teamId={teamId}")).Items);
        var moved = (await Admin.Get($"/api/Canvassers?teamId={otherTeamId}")).Items.Single()!;
        Assert.False(moved["isActive"]!.GetValue<bool>());
        Assert.Single((await Admin.Get($"/api/Canvassers?campaignId={campaignId}&isActive=false")).Items);

        (await Admin.Delete($"/api/Canvassers/{id}")).ShouldBe(HttpStatusCode.OK);
        (await Admin.Delete($"/api/Canvassers/{id}")).ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Rechaza_colportor_duplicado_invalido_o_de_equipo_inexistente()
    {
        var campaignId = await CreateCampaign();
        var teamId = await CreateTeam(campaignId);
        var otherTeamId = await CreateTeam(campaignId);
        var name = Unique("María López");
        (await Admin.Post("/api/Canvassers", CanvasserBody(teamId, name))).ShouldBe(HttpStatusCode.Created);
        // Mismo nombre en otro equipo de la misma campaña: es la misma persona.
        (await Admin.Post("/api/Canvassers", CanvasserBody(otherTeamId, name))).ShouldBe(HttpStatusCode.BadRequest).ShouldMention("Ya existe");
        (await Admin.Post("/api/Canvassers", CanvasserBody(teamId, ""))).ShouldBe(HttpStatusCode.BadRequest);
        (await Admin.Post("/api/Canvassers", CanvasserBody(999999, Unique("Huérfano")))).ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task El_lider_solo_gestiona_colportores_de_su_equipo()
    {
        var campaignId = await CreateCampaign();
        var ownTeamId = await CreateTeam(campaignId, LeaderId);
        var otherTeamId = await CreateTeam(campaignId);
        var otherCanvasserId = await CreateCanvasser(otherTeamId);

        var ownId = await CreateCanvasser(ownTeamId, Leader);
        (await Leader.Put($"/api/Canvassers/{ownId}", CanvasserBody(ownTeamId, Unique("Renombrado")))).ShouldBe(HttpStatusCode.OK);

        (await Leader.Post("/api/Canvassers", CanvasserBody(otherTeamId, Unique("Intruso")))).ShouldBe(HttpStatusCode.Forbidden);
        (await Leader.Put($"/api/Canvassers/{otherCanvasserId}", CanvasserBody(otherTeamId, "Cambiado"))).ShouldBe(HttpStatusCode.Forbidden);
        (await Leader.Delete($"/api/Canvassers/{otherCanvasserId}")).ShouldBe(HttpStatusCode.Forbidden);
        // Tampoco puede "robarse" un colportor moviéndolo a su equipo.
        (await Leader.Put($"/api/Canvassers/{otherCanvasserId}", CanvasserBody(ownTeamId, Unique("Robado")))).ShouldBe(HttpStatusCode.Forbidden);

        var visible = (await Leader.Get($"/api/Canvassers?campaignId={campaignId}")).ShouldBe(HttpStatusCode.OK).Items;
        Assert.Equal([ownId], visible.Select(c => c!["canvasserId"]!.GetValue<long>()));

        (await Leader.Delete($"/api/Canvassers/{ownId}")).ShouldBe(HttpStatusCode.OK);
    }
}
