using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using Features.Tests.Infraestructura;
using Shouldly;
using Xunit;

namespace Features.Tests.Revision;

/// <summary><c>GET /api/ensambles/pos/revision/historial/{id}</c>: detalle de solo lectura para ensambles aplicados o rechazados.</summary>
[Collection("Aplicar")]
public class DetalleHistorialRevisionTests(BaseDatos004Fixture fixture)
{
    private const int Esperanza = 59, ParqueCentral = 269, Gth = 70373;
    private static readonly DateTime Envio = new(2026, 11, 20, 9, 0, 0);
    private static readonly DateTime Limite = new(2026, 11, 21, 18, 0, 0);
    private string Cs => fixture.ConnectionString;

    private static HttpClient Cliente(ApiFactoryAplicar factory, string token)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    private async Task<int> EnRevisionAsync(int destino = Gth)
    {
        await Siembra1052.ExistenciasEsperanzaAsync(Cs);
        var id = await Siembra1052.EnsamblePos1052Async(Cs, Esperanza, TokenPruebas.UsuarioAId, destino);
        await ConsultasAplicar.PonerEnRevisionAsync(Cs, id, Envio, Limite);
        return id;
    }

    [Fact]
    public async Task Sin_sesion_o_sin_rol_responde_401_y_403()
    {
        var id = await EnRevisionAsync();
        using var factory = new ApiFactoryAplicar(fixture);
        using var anonimo = factory.CreateClient();
        using var cafeteria = Cliente(factory, TokenPruebas.GenerarTokenUsuarioA());

        (await anonimo.GetAsync($"/api/ensambles/pos/revision/historial/{id}")).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await cafeteria.GetAsync($"/api/ensambles/pos/revision/historial/{id}")).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Aplicado_devuelve_detalle_completo_costos_y_materias_primas()
    {
        var id = await EnRevisionAsync(Gth);
        using var factory = new ApiFactoryAplicar(fixture);
        using var revisor = Cliente(factory, TokenPruebas.GenerarTokenRevisor());
        using var soloGth = Cliente(factory, TokenPruebas.GenerarTokenRevisorSoloGth());

        (await revisor.ValidarAsync(id)).StatusCode.ShouldBe(HttpStatusCode.OK);

        var respuesta = await soloGth.GetAsync($"/api/ensambles/pos/revision/historial/{id}");
        var texto = await respuesta.Content.ReadAsStringAsync();
        respuesta.StatusCode.ShouldBe(HttpStatusCode.OK, texto);

        var json = JsonDocument.Parse(texto).RootElement;
        json.GetProperty("estado").GetString().ShouldBe("Aplicado");
        json.GetProperty("costo").GetDecimal().ShouldBeGreaterThan(0m);
        json.GetProperty("usuarioRevision").GetString().ShouldBe(TokenPruebas.RevisorId);
        json.GetProperty("renglones").GetArrayLength().ShouldBe(3);

        var mp = json.GetProperty("materiasPrimas");
        mp.ValueKind.ShouldBe(JsonValueKind.Object);
        mp.GetProperty("descargado").GetBoolean().ShouldBeTrue();
        mp.GetProperty("lineas").GetArrayLength().ShouldBeGreaterThan(0);
        mp.GetProperty("total").GetDecimal().ShouldBeGreaterThan(0m);

        texto.ShouldNotContain(AplicarHttp.CodigoValido);
        texto.ShouldNotContain("dpi", Case.Insensitive);
    }

    [Fact]
    public async Task Rechazado_devuelve_detalle_con_motivo_y_sin_materias_primas()
    {
        var id = await EnRevisionAsync(Gth);
        using var factory = new ApiFactoryAplicar(fixture);
        using var revisor = Cliente(factory, TokenPruebas.GenerarTokenRevisor());
        using var soloGth = Cliente(factory, TokenPruebas.GenerarTokenRevisorSoloGth());

        (await revisor.RechazarAsync(id, "Cantidad incorrecta")).StatusCode.ShouldBe(HttpStatusCode.NoContent);

        var respuesta = await soloGth.GetAsync($"/api/ensambles/pos/revision/historial/{id}");
        var texto = await respuesta.Content.ReadAsStringAsync();
        respuesta.StatusCode.ShouldBe(HttpStatusCode.OK, texto);

        var json = JsonDocument.Parse(texto).RootElement;
        json.GetProperty("estado").GetString().ShouldBe("Borrador");
        json.GetProperty("motivoRechazo").GetString().ShouldBe("Cantidad incorrecta");
        json.GetProperty("usuarioRevision").GetString().ShouldBe(TokenPruebas.RevisorId);
        json.GetProperty("materiasPrimas").ValueKind.ShouldBe(JsonValueKind.Null);
    }

    [Fact]
    public async Task Borrador_sin_revision_en_revision_otro_destino_o_inexistente_responden_404()
    {
        var enRevision = await EnRevisionAsync(Gth);
        var borrador = await Siembra1052.EnsamblePos1052Async(Cs, Esperanza, TokenPruebas.UsuarioAId, Gth);
        var otroDestino = await EnRevisionAsync(ParqueCentral);

        using var factory = new ApiFactoryAplicar(fixture);
        using var revisor = Cliente(factory, TokenPruebas.GenerarTokenRevisor());
        using var soloGth = Cliente(factory, TokenPruebas.GenerarTokenRevisorSoloGth());

        (await revisor.ValidarAsync(otroDestino)).StatusCode.ShouldBe(HttpStatusCode.OK);

        (await soloGth.GetAsync($"/api/ensambles/pos/revision/historial/{enRevision}")).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await soloGth.GetAsync($"/api/ensambles/pos/revision/historial/{borrador}")).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await soloGth.GetAsync($"/api/ensambles/pos/revision/historial/{otroDestino}")).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await soloGth.GetAsync("/api/ensambles/pos/revision/historial/987654")).StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }
}
