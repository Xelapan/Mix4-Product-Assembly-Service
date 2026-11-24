using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using Features.Tests.Infraestructura;
using Shouldly;
using Xunit;

namespace Features.Tests.Revision;

/// <summary>El detalle y el listado de la cafetería muestran quién envió, quién revisó, cuándo y por qué.</summary>
[Collection("Aplicar")]
public class TrazabilidadTests(BaseDatos004Fixture fixture)
{
    private const int Esperanza = 59, Gth = 70373;
    private static readonly DateTime Envio = new(2026, 11, 23, 9, 0, 0);
    private static readonly DateTime Limite = new(2026, 11, 24, 18, 0, 0);
    private string Cs => fixture.ConnectionString;

    private static HttpClient Cliente(ApiFactoryAplicar factory, string token)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    private async Task<int> EnRevisionAsync()
    {
        await Siembra1052.ExistenciasEsperanzaAsync(Cs);
        var id = await Siembra1052.EnsamblePos1052Async(Cs, Esperanza, TokenPruebas.UsuarioAId, Gth);
        await ConsultasAplicar.PonerEnRevisionAsync(Cs, id, Envio, Limite);
        return id;
    }

    private static async Task<JsonElement> DetalleAsync(HttpClient client, int id)
    {
        var respuesta = await client.GetAsync($"/api/ensambles/pos/{id}");
        var texto = await respuesta.Content.ReadAsStringAsync();
        respuesta.StatusCode.ShouldBe(HttpStatusCode.OK, texto);
        return JsonDocument.Parse(texto).RootElement;
    }

    [Fact]
    public async Task En_revision_el_detalle_trae_quien_envio_cuando_y_la_hora_limite()
    {
        var id = await EnRevisionAsync();
        using var factory = new ApiFactoryAplicar(fixture);
        using var cafeteria = Cliente(factory, TokenPruebas.GenerarTokenUsuarioA());

        var json = await DetalleAsync(cafeteria, id);

        json.GetProperty("estado").GetString().ShouldBe("EnRevision");
        json.GetProperty("usuarioEnvio").GetString().ShouldBe(TokenPruebas.UsuarioAId);   // sin fila en aspnet_Users se muestra el id
        json.GetProperty("fechaEnvio").GetDateTime().ShouldBe(Envio);
        json.GetProperty("fechaLimite").GetDateTime().ShouldBe(Limite);
        json.GetProperty("usuarioRevision").ValueKind.ShouldBe(JsonValueKind.Null);
        json.GetProperty("fechaRevision").ValueKind.ShouldBe(JsonValueKind.Null);
        json.GetProperty("motivoRechazo").ValueKind.ShouldBe(JsonValueKind.Null);
        json.GetProperty("aplicadoAutomatico").GetBoolean().ShouldBeFalse();
    }

    [Fact]
    public async Task Validado_el_detalle_trae_quien_valido_y_ya_no_tiene_hora_limite()
    {
        var id = await EnRevisionAsync();
        using var factory = new ApiFactoryAplicar(fixture);
        using var revisor = Cliente(factory, TokenPruebas.GenerarTokenRevisor());
        using var cafeteria = Cliente(factory, TokenPruebas.GenerarTokenUsuarioA());
        (await revisor.ValidarAsync(id)).StatusCode.ShouldBe(HttpStatusCode.OK);

        var json = await DetalleAsync(cafeteria, id);

        json.GetProperty("estado").GetString().ShouldBe("Aplicado");
        json.GetProperty("usuarioEnvio").GetString().ShouldBe(TokenPruebas.UsuarioAId);
        json.GetProperty("usuarioRevision").GetString().ShouldBe(TokenPruebas.RevisorId);
        json.GetProperty("fechaRevision").ValueKind.ShouldBe(JsonValueKind.String);
        json.GetProperty("aplicadoAutomatico").GetBoolean().ShouldBeFalse();
        json.GetProperty("fechaLimite").ValueKind.ShouldBe(JsonValueKind.Null);
        json.GetProperty("motivoRechazo").ValueKind.ShouldBe(JsonValueKind.Null);
    }

    [Fact]
    public async Task Rechazado_el_borrador_muestra_el_motivo_y_quien_lo_rechazo()
    {
        var id = await EnRevisionAsync();
        using var factory = new ApiFactoryAplicar(fixture);
        using var revisor = Cliente(factory, TokenPruebas.GenerarTokenRevisor());
        using var cafeteria = Cliente(factory, TokenPruebas.GenerarTokenUsuarioA());
        (await revisor.RechazarAsync(id, "Faltan las bebidas")).StatusCode.ShouldBe(HttpStatusCode.NoContent);

        var json = await DetalleAsync(cafeteria, id);

        json.GetProperty("estado").GetString().ShouldBe("Borrador");
        json.GetProperty("motivoRechazo").GetString().ShouldBe("Faltan las bebidas");
        json.GetProperty("usuarioRevision").GetString().ShouldBe(TokenPruebas.RevisorId);
        json.GetProperty("fechaRevision").ValueKind.ShouldBe(JsonValueKind.String);
        json.GetProperty("fechaLimite").ValueKind.ShouldBe(JsonValueKind.Null);
    }

    [Fact]
    public async Task Un_aplicado_anterior_a_la_feature_se_lee_con_los_datos_de_revision_vacios_y_sin_errores()
    {
        await Siembra1052.ExistenciasEsperanzaAsync(Cs);
        var id = await Siembra1052.EnsamblePos1052Async(Cs, Esperanza, TokenPruebas.UsuarioAId, Gth);
        await ConsultasAplicar.FijarEstadoAsync(Cs, id, 1);   // aplicado antes de existir la revisión: sin columnas de revisión
        using var factory = new ApiFactoryAplicar(fixture);
        using var cafeteria = Cliente(factory, TokenPruebas.GenerarTokenUsuarioA());

        var json = await DetalleAsync(cafeteria, id);

        json.GetProperty("estado").GetString().ShouldBe("Aplicado");
        foreach (var campo in new[] { "usuarioEnvio", "fechaEnvio", "usuarioRevision", "fechaRevision", "motivoRechazo", "fechaLimite" })
            json.GetProperty(campo).ValueKind.ShouldBe(JsonValueKind.Null, campo);
        json.GetProperty("aplicadoAutomatico").GetBoolean().ShouldBeFalse();
    }

    [Fact]
    public async Task El_listado_filtra_por_estado_EnRevision_y_el_resumen_cuenta_los_en_revision()
    {
        var id = await EnRevisionAsync();
        using var factory = new ApiFactoryAplicar(fixture);
        using var cafeteria = Cliente(factory, TokenPruebas.GenerarTokenUsuarioA());

        var respuesta = await cafeteria.GetAsync("/api/ensambles/pos?fechaInicio=2026-10-01&fechaFin=2026-12-31&estado=EnRevision&tamano=100");

        var texto = await respuesta.Content.ReadAsStringAsync();
        respuesta.StatusCode.ShouldBe(HttpStatusCode.OK, texto);
        var json = JsonDocument.Parse(texto).RootElement;
        var elementos = json.GetProperty("elementos").EnumerateArray().ToList();
        elementos.ShouldAllBe(e => e.GetProperty("estado").GetString() == "EnRevision");
        elementos.ShouldContain(e => e.GetProperty("idEnsamblePos").GetInt32() == id);
        json.GetProperty("resumen").GetProperty("totalEnRevision").GetInt32().ShouldBeGreaterThan(0);
    }

    [Fact]
    public async Task Un_estado_que_no_existe_en_el_filtro_responde_400()
    {
        using var factory = new ApiFactoryAplicar(fixture);
        using var cafeteria = Cliente(factory, TokenPruebas.GenerarTokenUsuarioA());

        (await cafeteria.GetAsync("/api/ensambles/pos?fechaInicio=2026-10-01&fechaFin=2026-12-31&estado=Pendiente")).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }
}
