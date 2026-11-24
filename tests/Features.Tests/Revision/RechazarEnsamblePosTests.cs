using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Features.Tests.Infraestructura;
using Shouldly;
using Xunit;

namespace Features.Tests.Revision;

/// <summary><c>POST /api/ensambles/pos/{id}/rechazar</c>: el destino devuelve el ensamble a la cafetería con un motivo.</summary>
[Collection("Aplicar")]
public class RechazarEnsamblePosTests(BaseDatos004Fixture fixture)
{
    private const int Esperanza = 59, ParqueCentral = 269, Gth = 70373;
    private string Cs => fixture.ConnectionString;

    private static HttpClient Cliente(ApiFactoryAplicar factory, string token)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    private async Task<int> EnRevisionAsync(int destino = Gth, string creador = TokenPruebas.UsuarioAId)
    {
        await Siembra1052.ExistenciasEsperanzaAsync(Cs);
        var id = await Siembra1052.EnsamblePos1052Async(Cs, Esperanza, creador, destino);
        var envio = DateTime.Now;
        await ConsultasAplicar.PonerEnRevisionAsync(Cs, id, envio, envio.Date.AddDays(1).AddHours(18), creador);
        return id;
    }

    private static async Task<string> Detalle(HttpResponseMessage r) =>
        JsonDocument.Parse(await r.Content.ReadAsStringAsync()).RootElement.GetProperty("detail").GetString()!;

    [Fact]
    public async Task Rechazar_con_motivo_responde_204_vuelve_a_borrador_y_guarda_quien_cuando_y_el_motivo()
    {
        var id = await EnRevisionAsync();
        using var factory = new ApiFactoryAplicar(fixture);
        using var client = Cliente(factory, TokenPruebas.GenerarTokenRevisor(nameIdentifier: "9001"));

        var respuesta = await client.RechazarAsync(id, "  Faltan las bebidas del grupo  ");

        respuesta.StatusCode.ShouldBe(HttpStatusCode.NoContent, await respuesta.Content.ReadAsStringAsync());
        var revision = await ConsultasAplicar.RevisionAsync(Cs, id);
        revision.Estado.ShouldBe((byte)0);
        revision.IdUsuarioRevision.ShouldBe(TokenPruebas.RevisorId);
        revision.IdUsuarioMix4Revision.ShouldBe(9001);
        revision.FechaRevision.ShouldNotBeNull();
        revision.MotivoRechazo.ShouldBe("Faltan las bebidas del grupo");
        revision.FechaProximoIntento.ShouldBeNull();
        revision.AplicadoAutomatico.ShouldBeFalse();
        (await ConsultasAplicar.MovimientosDeEnsamblePosAsync(Cs, id)).ShouldBeEmpty();
    }

    [Fact]
    public async Task La_cafeteria_ve_el_motivo_en_el_detalle_corrige_y_reenvia_con_una_revision_nueva()
    {
        var id = await EnRevisionAsync();
        using var factory = new ApiFactoryAplicar(fixture);
        using var revisor = Cliente(factory, TokenPruebas.GenerarTokenRevisor());
        using var cafeteria = Cliente(factory, TokenPruebas.GenerarTokenUsuarioA());
        (await revisor.RechazarAsync(id, "Cambie las cantidades")).StatusCode.ShouldBe(HttpStatusCode.NoContent);

        var detalle = await cafeteria.GetAsync($"/api/ensambles/pos/{id}");

        var json = JsonDocument.Parse(await detalle.Content.ReadAsStringAsync()).RootElement;
        json.GetProperty("estado").GetString().ShouldBe("Borrador");
        json.GetProperty("motivoRechazo").GetString().ShouldBe("Cambie las cantidades");
        // El revisor de prueba no tiene fila en aspnet_Users: se muestra su id, como con cualquier usuario sin nombre.
        json.GetProperty("usuarioRevision").GetString().ShouldBe(TokenPruebas.RevisorId);
        json.GetProperty("fechaRevision").ValueKind.ShouldNotBe(JsonValueKind.Null);

        // Vuelve a ser editable y se reenvía: la revisión anterior se limpia.
        (await cafeteria.PutAsJsonAsync($"/api/ensambles/pos/{id}/encabezado", new { idMotivo = 43, observaciones = "Corregido", idDestino = Gth }))
            .StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await cafeteria.EnviarARevisionAsync(id)).StatusCode.ShouldBe(HttpStatusCode.NoContent);

        var revision = await ConsultasAplicar.RevisionAsync(Cs, id);
        revision.Estado.ShouldBe((byte)2);
        revision.MotivoRechazo.ShouldBeNull();
        revision.IdUsuarioRevision.ShouldBeNull();
        revision.FechaRevision.ShouldBeNull();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Rechazar_sin_motivo_responde_400_y_sigue_en_revision(string? motivo)
    {
        var id = await EnRevisionAsync();
        using var factory = new ApiFactoryAplicar(fixture);
        using var client = Cliente(factory, TokenPruebas.GenerarTokenRevisor());

        var respuesta = await client.RechazarAsync(id, motivo);

        respuesta.StatusCode.ShouldBe(HttpStatusCode.BadRequest, await respuesta.Content.ReadAsStringAsync());
        (await ConsultasAplicar.RevisionAsync(Cs, id)).Estado.ShouldBe((byte)2);
    }

    [Fact]
    public async Task Rechazar_sin_cuerpo_responde_400()
    {
        var id = await EnRevisionAsync();
        using var factory = new ApiFactoryAplicar(fixture);
        using var client = Cliente(factory, TokenPruebas.GenerarTokenRevisor());

        var respuesta = await client.PostAsync($"/api/ensambles/pos/{id}/rechazar", null);

        respuesta.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await ConsultasAplicar.RevisionAsync(Cs, id)).Estado.ShouldBe((byte)2);
    }

    [Fact]
    public async Task El_motivo_acepta_500_caracteres_y_rechaza_501()
    {
        var largo = await EnRevisionAsync();
        var justo = await EnRevisionAsync();
        using var factory = new ApiFactoryAplicar(fixture);
        using var client = Cliente(factory, TokenPruebas.GenerarTokenRevisor());

        (await client.RechazarAsync(largo, new string('x', 501))).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await client.RechazarAsync(justo, new string('x', 500))).StatusCode.ShouldBe(HttpStatusCode.NoContent);

        (await ConsultasAplicar.RevisionAsync(Cs, largo)).Estado.ShouldBe((byte)2);
        (await ConsultasAplicar.RevisionAsync(Cs, justo)).MotivoRechazo!.Length.ShouldBe(500);
    }

    [Fact]
    public async Task Sin_el_rol_responde_403_un_destino_ajeno_404_y_sin_sesion_401()
    {
        var id = await EnRevisionAsync();
        var deOtroDestino = await EnRevisionAsync(ParqueCentral);
        using var factory = new ApiFactoryAplicar(fixture);
        using var cafeteria = Cliente(factory, TokenPruebas.GenerarTokenUsuarioA());
        using var soloGth = Cliente(factory, TokenPruebas.GenerarTokenRevisorSoloGth());
        using var sinSesion = factory.CreateClient();

        (await cafeteria.RechazarAsync(id, "x")).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await soloGth.RechazarAsync(deOtroDestino, "x")).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await soloGth.RechazarAsync(987654, "x")).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await sinSesion.RechazarAsync(id, "x")).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);

        (await ConsultasAplicar.RevisionAsync(Cs, id)).Estado.ShouldBe((byte)2);
        (await ConsultasAplicar.RevisionAsync(Cs, deOtroDestino)).Estado.ShouldBe((byte)2);
    }

    [Fact]
    public async Task Quien_creo_el_ensamble_no_puede_rechazarlo()
    {
        var id = await EnRevisionAsync(creador: TokenPruebas.RevisorId);
        using var factory = new ApiFactoryAplicar(fixture);
        using var client = Cliente(factory, TokenPruebas.GenerarTokenRevisor());

        var respuesta = await client.RechazarAsync(id, "x");

        respuesta.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        (await Detalle(respuesta)).ShouldBe("Quien creó el ensamble no puede validarlo ni rechazarlo.");
        (await ConsultasAplicar.RevisionAsync(Cs, id)).Estado.ShouldBe((byte)2);
    }

    [Fact]
    public async Task Rechazar_un_borrador_o_dos_veces_responde_422_porque_no_esta_en_revision()
    {
        var borrador = await Siembra1052.EnsamblePos1052Async(Cs, Esperanza, TokenPruebas.UsuarioAId, Gth);
        var id = await EnRevisionAsync();
        using var factory = new ApiFactoryAplicar(fixture);
        using var client = Cliente(factory, TokenPruebas.GenerarTokenRevisor());
        (await client.RechazarAsync(id, "Primera vez")).StatusCode.ShouldBe(HttpStatusCode.NoContent);

        var sobreBorrador = await client.RechazarAsync(borrador, "x");
        var segunda = await client.RechazarAsync(id, "Segunda vez");

        sobreBorrador.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        (await Detalle(sobreBorrador)).ShouldBe("El ensamble no está en revisión.");
        segunda.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        (await ConsultasAplicar.RevisionAsync(Cs, id)).MotivoRechazo.ShouldBe("Primera vez");
    }
}
