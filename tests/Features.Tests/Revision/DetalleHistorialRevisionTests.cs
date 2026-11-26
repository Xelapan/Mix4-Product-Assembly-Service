using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using Features.Tests.Infraestructura;
using Shouldly;
using Xunit;

namespace Features.Tests.Revision;

/// <summary><c>GET /api/ensambles/pos/revision/historial/{id}</c>: detalle de solo lectura para ensambles aplicados o completados.</summary>
[Collection("Aplicar")]
public class DetalleHistorialRevisionTests(BaseDatos004Fixture fixture)
{
    private const int Esperanza = 59, ParqueCentral = 269, Gth = 70373;
    private string Cs => fixture.ConnectionString;

    private static HttpClient Cliente(ApiFactoryAplicar factory, string token)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    private async Task<int> AplicadoAsync(int destino = Gth)
    {
        await Siembra1052.ExistenciasEsperanzaAsync(Cs);
        var id = await Siembra1052.EnsamblePos1052Async(Cs, Esperanza, TokenPruebas.UsuarioAId, destino);
        using var factory = new ApiFactoryAplicar(fixture);
        using var cafeteria = Cliente(factory, TokenPruebas.GenerarTokenUsuarioA());
        (await cafeteria.AplicarAsync(id)).StatusCode.ShouldBe(HttpStatusCode.OK);
        return id;
    }

    [Fact]
    public async Task Sin_sesion_o_sin_rol_responde_401_y_403()
    {
        var id = await AplicadoAsync();
        using var factory = new ApiFactoryAplicar(fixture);
        using var anonimo = factory.CreateClient();
        using var cafeteria = Cliente(factory, TokenPruebas.GenerarTokenUsuarioA());

        (await anonimo.GetAsync($"/api/ensambles/pos/revision/historial/{id}")).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await cafeteria.GetAsync($"/api/ensambles/pos/revision/historial/{id}")).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Aplicado_devuelve_detalle_completo_costos_y_materias_primas()
    {
        var id = await AplicadoAsync(Gth);
        using var factory = new ApiFactoryAplicar(fixture);
        using var soloGth = Cliente(factory, TokenPruebas.GenerarTokenRevisorSoloGth());

        var respuesta = await soloGth.GetAsync($"/api/ensambles/pos/revision/historial/{id}");
        var texto = await respuesta.Content.ReadAsStringAsync();
        respuesta.StatusCode.ShouldBe(HttpStatusCode.OK, texto);

        var json = JsonDocument.Parse(texto).RootElement;
        json.GetProperty("estado").GetString().ShouldBe("Aplicado");
        json.GetProperty("costo").GetDecimal().ShouldBeGreaterThan(0m);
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
    public async Task Completado_devuelve_detalle_sin_materias_primas()
    {
        await Siembra1052.ExistenciasEsperanzaAsync(Cs);
        var id = await Siembra1052.EnsamblePos1052Async(Cs, Esperanza, TokenPruebas.UsuarioAId, Gth);
        await ConsultasAplicar.AsignarResponsableAsync(Cs, id, AplicarHttp.IdResponsableValido);
        await ConsultasAplicar.FijarEstadoAsync(Cs, id, 3);
        using var factory = new ApiFactoryAplicar(fixture);
        using var soloGth = Cliente(factory, TokenPruebas.GenerarTokenRevisorSoloGth());

        var respuesta = await soloGth.GetAsync($"/api/ensambles/pos/revision/historial/{id}");
        var texto = await respuesta.Content.ReadAsStringAsync();
        respuesta.StatusCode.ShouldBe(HttpStatusCode.OK, texto);

        var json = JsonDocument.Parse(texto).RootElement;
        json.GetProperty("estado").GetString().ShouldBe("Completado");
        json.GetProperty("materiasPrimas").ValueKind.ShouldBe(JsonValueKind.Null);
    }

    [Fact]
    public async Task Borrador_otro_destino_o_inexistente_responden_404()
    {
        var borrador = await Siembra1052.EnsamblePos1052Async(Cs, Esperanza, TokenPruebas.UsuarioAId, Gth);
        var otroDestino = await AplicadoAsync(ParqueCentral);

        using var factory = new ApiFactoryAplicar(fixture);
        using var soloGth = Cliente(factory, TokenPruebas.GenerarTokenRevisorSoloGth());

        (await soloGth.GetAsync($"/api/ensambles/pos/revision/historial/{borrador}")).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await soloGth.GetAsync($"/api/ensambles/pos/revision/historial/{otroDestino}")).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await soloGth.GetAsync("/api/ensambles/pos/revision/historial/987654")).StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }
}
