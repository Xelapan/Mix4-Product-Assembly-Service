using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using Features.Tests.Infraestructura;
using Microsoft.Extensions.DependencyInjection;
using mix4_product_assembly_service.Features.EnsambleCafeteria.AutoAplicarEnsamblesPos;
using Shouldly;
using Xunit;

namespace Features.Tests.Revision;

/// <summary><c>GET /api/ensambles/pos/revision/historial</c>: listado paginado del historial para el revisor.</summary>
[Collection("Aplicar")]
public class ListarHistorialRevisionTests(BaseDatos004Fixture fixture)
{
    private const int Esperanza = 59, ParqueCentral = 269, Gth = 70373;
    private static readonly DateTime Envio = new(2026, 11, 20, 9, 0, 0);
    private static readonly DateTime Vencimiento = new(2026, 11, 21, 18, 0, 0);
    private string Cs => fixture.ConnectionString;

    private static HttpClient Cliente(ApiFactoryAplicar factory, string token)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    private async Task<int> CrearEnRevisionAsync(int destino = Gth, DateTime? fecha = null)
    {
        await Siembra1052.ExistenciasEsperanzaAsync(Cs);
        var id = await Siembra1052.EnsamblePos1052Async(Cs, Esperanza, TokenPruebas.UsuarioAId, destino);
        if (fecha is { } f) await ConsultasAplicar.FijarFechaAsync(Cs, id, f);
        await ConsultasAplicar.PonerEnRevisionAsync(Cs, id, Envio, Vencimiento);
        return id;
    }

    private static async Task<JsonElement> ObtenerJsonAsync(HttpResponseMessage respuesta)
    {
        var texto = await respuesta.Content.ReadAsStringAsync();
        respuesta.StatusCode.ShouldBe(HttpStatusCode.OK, texto);
        return JsonDocument.Parse(texto).RootElement;
    }

    [Fact]
    public async Task Sin_sesion_o_sin_rol_responde_401_y_403()
    {
        using var factory = new ApiFactoryAplicar(fixture);
        using var anonimo = factory.CreateClient();
        using var cafeteria = Cliente(factory, TokenPruebas.GenerarTokenUsuarioA());

        (await anonimo.GetAsync("/api/ensambles/pos/revision/historial?fechaInicio=2026-11-01&fechaFin=2026-11-30"))
            .StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await cafeteria.GetAsync("/api/ensambles/pos/revision/historial?fechaInicio=2026-11-01&fechaFin=2026-11-30"))
            .StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Destino_no_asignado_en_filtro_responde_403()
    {
        using var factory = new ApiFactoryAplicar(fixture);
        using var soloGth = Cliente(factory, TokenPruebas.GenerarTokenRevisorSoloGth());

        (await soloGth.GetAsync($"/api/ensambles/pos/revision/historial?fechaInicio=2026-11-01&fechaFin=2026-11-30&destinos={ParqueCentral}"))
            .StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Muestra_validados_autoaplicados_y_rechazados_de_sus_destinos_y_excluye_borradores_sin_revision_y_en_revision()
    {
        var validado = await CrearEnRevisionAsync(Gth, new DateTime(2026, 11, 18, 8, 0, 0));
        var rechazado = await CrearEnRevisionAsync(Gth, new DateTime(2026, 11, 19, 8, 0, 0));
        var enRevision = await CrearEnRevisionAsync(Gth, new DateTime(2026, 11, 20, 8, 0, 0));
        var borradorSinRevision = await Siembra1052.EnsamblePos1052Async(Cs, Esperanza, TokenPruebas.UsuarioAId, Gth);
        var otroDestino = await CrearEnRevisionAsync(ParqueCentral, new DateTime(2026, 11, 18, 9, 0, 0));

        using var factory = new ApiFactoryAplicar(fixture);
        using var revisorGeneral = Cliente(factory, TokenPruebas.GenerarTokenRevisor());
        using var soloGth = Cliente(factory, TokenPruebas.GenerarTokenRevisorSoloGth());

        (await revisorGeneral.ValidarAsync(validado)).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await revisorGeneral.RechazarAsync(rechazado, "Falta bebida")).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await revisorGeneral.ValidarAsync(otroDestino)).StatusCode.ShouldBe(HttpStatusCode.OK);

        var hoy = DateTime.Today;
        var inicio = new DateTime(hoy.Year, hoy.Month, 1).ToString("yyyy-MM-dd");
        var fin = hoy.AddDays(1).ToString("yyyy-MM-dd");

        var json = await ObtenerJsonAsync(await soloGth.GetAsync(
            $"/api/ensambles/pos/revision/historial?fechaInicio={inicio}&fechaFin={fin}&tamano=100"));

        var elementos = json.GetProperty("elementos").EnumerateArray().ToList();
        var ids = elementos.Select(e => e.GetProperty("idEnsamblePos").GetInt32()).ToList();

        ids.ShouldContain(validado);
        ids.ShouldContain(rechazado);
        ids.ShouldNotContain(enRevision);
        ids.ShouldNotContain(borradorSinRevision);
        ids.ShouldNotContain(otroDestino);

        var filaValidado = elementos.Single(e => e.GetProperty("idEnsamblePos").GetInt32() == validado);
        filaValidado.GetProperty("estado").GetString().ShouldBe("Aplicado");
        filaValidado.GetProperty("aplicadoAutomatico").GetBoolean().ShouldBeFalse();
        filaValidado.GetProperty("usuarioEnvio").GetString().ShouldBe(TokenPruebas.UsuarioAId);
        filaValidado.GetProperty("usuarioRevision").GetString().ShouldBe(TokenPruebas.RevisorId);
        filaValidado.GetProperty("costo").GetDecimal().ShouldBeGreaterThan(0m);
        filaValidado.GetProperty("responsable").GetString().ShouldBe(AplicarHttp.NombreResponsableValido);

        var filaRechazado = elementos.Single(e => e.GetProperty("idEnsamblePos").GetInt32() == rechazado);
        filaRechazado.GetProperty("estado").GetString().ShouldBe("Borrador");
        filaRechazado.GetProperty("motivoRechazo").GetString().ShouldBe("Falta bebida");
        filaRechazado.GetProperty("usuarioRevision").GetString().ShouldBe(TokenPruebas.RevisorId);

        json.GetProperty("destinosAsignados").EnumerateArray().Select(d => d.GetProperty("idEntidad").GetInt32()).ShouldBe([Gth]);
        json.GetProperty("bodegasOrigen").GetArrayLength().ShouldBeGreaterThan(0);

        var textoCrudo = JsonSerializer.Serialize(json);
        textoCrudo.ShouldNotContain(AplicarHttp.CodigoValido);
    }

    [Fact]
    public async Task Filtra_autoaplicados_muestra_Sistema_y_resume_correctamente()
    {
        var auto = await CrearEnRevisionAsync(Gth, new DateTime(2026, 11, 20, 8, 0, 0));
        var reloj = new RelojAjustable(Vencimiento.AddMinutes(1));
        using var factory = new ApiFactoryReloj(fixture, reloj);
        var worker = factory.Services.GetRequiredService<AutoAplicacionWorker>();
        (await worker.EjecutarCicloAsync(CancellationToken.None)).ShouldBeGreaterThanOrEqualTo(1);

        using var soloGth = Cliente(factory, TokenPruebas.GenerarTokenRevisorSoloGth());
        var json = await ObtenerJsonAsync(await soloGth.GetAsync(
            "/api/ensambles/pos/revision/historial?fechaInicio=2026-11-20&fechaFin=2026-11-22&estado=Aplicado&aplicadoAutomatico=true&usuarioRevision=Sistema&tipoFecha=revision&ordenarPor=costo&direccion=desc&tamano=100"));

        var elementos = json.GetProperty("elementos").EnumerateArray().ToList();
        var fila = elementos.Single(e => e.GetProperty("idEnsamblePos").GetInt32() == auto);
        fila.GetProperty("aplicadoAutomatico").GetBoolean().ShouldBeTrue();
        fila.GetProperty("usuarioRevision").GetString().ShouldBe("Sistema");

        var resumen = json.GetProperty("resumen");
        resumen.GetProperty("totalAutoAplicados").GetInt32().ShouldBeGreaterThanOrEqualTo(1);
        resumen.GetProperty("totalValidados").GetInt32().ShouldBe(0);
        resumen.GetProperty("totalRechazados").GetInt32().ShouldBe(0);
        resumen.GetProperty("costoAplicado").GetDecimal().ShouldBeGreaterThan(0m);
    }

    [Fact]
    public async Task Parametros_invalidos_responden_400()
    {
        using var factory = new ApiFactoryAplicar(fixture);
        using var soloGth = Cliente(factory, TokenPruebas.GenerarTokenRevisorSoloGth());

        (await soloGth.GetAsync("/api/ensambles/pos/revision/historial?fechaInicio=2026-11-01&fechaFin=2026-11-30&estado=EnRevision"))
            .StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await soloGth.GetAsync("/api/ensambles/pos/revision/historial?fechaInicio=2026-11-01&fechaFin=2026-11-30&tipoFecha=otro"))
            .StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await soloGth.GetAsync("/api/ensambles/pos/revision/historial?fechaInicio=2026-11-01&fechaFin=2026-11-30&ordenarPor=invalido"))
            .StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await soloGth.GetAsync("/api/ensambles/pos/revision/historial"))
            .StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }
}
