using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using Features.Tests.Infraestructura;
using Shouldly;
using Xunit;

namespace Features.Tests.Revision;

/// <summary>El detalle y el listado de la cafetería muestran la trazabilidad de quién creó y aplicó el ensamble.</summary>
[Collection("Aplicar")]
public class TrazabilidadTests(BaseDatos004Fixture fixture)
{
    private const int Esperanza = 59, Gth = 70373;
    private static readonly DateTime FechaAplicado = new(2026, 11, 23, 9, 0, 0);
    private string Cs => fixture.ConnectionString;

    private static HttpClient Cliente(ApiFactoryAplicar factory, string token)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    private static async Task<JsonElement> DetalleAsync(HttpClient client, int id)
    {
        var respuesta = await client.GetAsync($"/api/ensambles/pos/{id}");
        var texto = await respuesta.Content.ReadAsStringAsync();
        respuesta.StatusCode.ShouldBe(HttpStatusCode.OK, texto);
        return JsonDocument.Parse(texto).RootElement;
    }

    [Fact]
    public async Task Aplicado_el_detalle_trae_quien_aplico_y_fecha_aplicado()
    {
        await Siembra1052.ExistenciasEsperanzaAsync(Cs);
        var id = await Siembra1052.EnsamblePos1052Async(Cs, Esperanza, TokenPruebas.UsuarioAId, Gth);
        await ConsultasAplicar.PonerAplicadoPendienteAsync(Cs, id, FechaAplicado);
        using var factory = new ApiFactoryAplicar(fixture);
        using var cafeteria = Cliente(factory, TokenPruebas.GenerarTokenUsuarioA());

        var json = await DetalleAsync(cafeteria, id);

        json.GetProperty("estado").GetString().ShouldBe("Aplicado");
        json.GetProperty("usuarioAplico").GetString().ShouldBe(TokenPruebas.UsuarioAId);
        json.GetProperty("fechaAplicado").GetDateTime().ShouldBe(FechaAplicado);
    }

    [Fact]
    public async Task Un_aplicado_anterior_a_la_feature_se_lee_sin_errores()
    {
        await Siembra1052.ExistenciasEsperanzaAsync(Cs);
        var id = await Siembra1052.EnsamblePos1052Async(Cs, Esperanza, TokenPruebas.UsuarioAId, Gth);
        await ConsultasAplicar.FijarEstadoAsync(Cs, id, 1);
        using var factory = new ApiFactoryAplicar(fixture);
        using var cafeteria = Cliente(factory, TokenPruebas.GenerarTokenUsuarioA());

        var json = await DetalleAsync(cafeteria, id);

        json.GetProperty("estado").GetString().ShouldBe("Aplicado");
        json.GetProperty("usuarioAplico").ValueKind.ShouldBe(JsonValueKind.Null);
    }

    [Fact]
    public async Task El_listado_filtra_por_estado_Completado_y_el_resumen_cuenta_los_completados()
    {
        await Siembra1052.ExistenciasEsperanzaAsync(Cs);
        var id = await Siembra1052.EnsamblePos1052Async(Cs, Esperanza, TokenPruebas.UsuarioAId, Gth);
        await ConsultasAplicar.FijarEstadoAsync(Cs, id, 3);
        using var factory = new ApiFactoryAplicar(fixture);
        using var cafeteria = Cliente(factory, TokenPruebas.GenerarTokenUsuarioA());

        var respuesta = await cafeteria.GetAsync("/api/ensambles/pos?fechaInicio=2026-10-01&fechaFin=2026-12-31&estado=Completado&tamano=100");

        var texto = await respuesta.Content.ReadAsStringAsync();
        respuesta.StatusCode.ShouldBe(HttpStatusCode.OK, texto);
        var json = JsonDocument.Parse(texto).RootElement;
        var elementos = json.GetProperty("elementos").EnumerateArray().ToList();
        elementos.ShouldAllBe(e => e.GetProperty("estado").GetString() == "Completado");
        elementos.ShouldContain(e => e.GetProperty("idEnsamblePos").GetInt32() == id);
        json.GetProperty("resumen").GetProperty("totalCompletados").GetInt32().ShouldBeGreaterThan(0);
    }

    [Fact]
    public async Task Un_estado_que_no_existe_en_el_filtro_responde_400()
    {
        using var factory = new ApiFactoryAplicar(fixture);
        using var cafeteria = Cliente(factory, TokenPruebas.GenerarTokenUsuarioA());

        (await cafeteria.GetAsync("/api/ensambles/pos?fechaInicio=2026-10-01&fechaFin=2026-12-31&estado=Pendiente")).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }
}
