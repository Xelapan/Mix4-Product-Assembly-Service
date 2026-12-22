using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using Features.Tests.Infraestructura;
using Shouldly;
using Xunit;

namespace Features.Tests.Revision;

/// <summary><c>GET /api/ensambles/pos/revision/historial</c>: listado paginado del historial por destino.</summary>
[Collection("Aplicar")]
public class ListarHistorialRevisionTests(BaseDatos004Fixture fixture)
{
    private const int Esperanza = 59, ParqueCentral = 269, Gth = 70373, Direccion = 170;
    private static readonly DateTime Aplicacion = new(2026, 11, 20, 9, 0, 0);
    private string Cs => fixture.ConnectionString;

    private static HttpClient Cliente(ApiFactoryAplicar factory, string token)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    private async Task<int> CrearAplicadoAsync(int destino = Gth, DateTime? fecha = null)
    {
        await Siembra1052.ExistenciasEsperanzaAsync(Cs);
        var id = await Siembra1052.EnsamblePos1052Async(Cs, Esperanza, TokenPruebas.UsuarioAId, destino);
        if (fecha is { } f) await ConsultasAplicar.FijarFechaAsync(Cs, id, f);
        await ConsultasAplicar.PonerAplicadoPendienteAsync(Cs, id, Aplicacion);
        return id;
    }

    private async Task<int> CrearCompletadoAsync(int destino = Gth, DateTime? fecha = null)
    {
        await Siembra1052.ExistenciasEsperanzaAsync(Cs);
        var id = await Siembra1052.EnsamblePos1052Async(Cs, Esperanza, TokenPruebas.UsuarioAId, destino);
        if (fecha is { } f) await ConsultasAplicar.FijarFechaAsync(Cs, id, f);
        await ConsultasAplicar.AsignarResponsableAsync(Cs, id, AplicarHttp.IdResponsableValido);
        await ConsultasAplicar.FijarEstadoAsync(Cs, id, 3);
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
    public async Task Muestra_aplicados_y_completados_de_sus_destinos_y_excluye_borradores_y_otros_destinos()
    {
        var hoy = DateTime.Today;
        var aplicado = await CrearAplicadoAsync(Gth, hoy.AddHours(8));
        var completado = await CrearCompletadoAsync(Gth, hoy.AddHours(9));
        var borrador = await Siembra1052.EnsamblePos1052Async(Cs, Esperanza, TokenPruebas.UsuarioAId, Gth);
        var otroDestino = await CrearAplicadoAsync(ParqueCentral, hoy.AddHours(10));

        using var factory = new ApiFactoryAplicar(fixture);
        using var soloGth = Cliente(factory, TokenPruebas.GenerarTokenRevisorSoloGth());

        var inicio = hoy.AddDays(-1).ToString("yyyy-MM-dd");
        var fin = hoy.AddDays(1).ToString("yyyy-MM-dd");

        var json = await ObtenerJsonAsync(await soloGth.GetAsync(
            $"/api/ensambles/pos/revision/historial?fechaInicio={inicio}&fechaFin={fin}&tamano=100"));

        var elementos = json.GetProperty("elementos").EnumerateArray().ToList();
        var ids = elementos.Select(e => e.GetProperty("idEnsamblePos").GetInt32()).ToList();

        ids.ShouldContain(aplicado);
        ids.ShouldContain(completado);
        ids.ShouldNotContain(borrador);
        ids.ShouldNotContain(otroDestino);

        var filaAplicado = elementos.Single(e => e.GetProperty("idEnsamblePos").GetInt32() == aplicado);
        filaAplicado.GetProperty("estado").GetString().ShouldBe("Aplicado");
        filaAplicado.GetProperty("usuarioAplico").GetString().ShouldBe(TokenPruebas.UsuarioAId);
        filaAplicado.GetProperty("responsable").GetString().ShouldBe(AplicarHttp.NombreResponsableValido);

        var filaCompletado = elementos.Single(e => e.GetProperty("idEnsamblePos").GetInt32() == completado);
        filaCompletado.GetProperty("estado").GetString().ShouldBe("Completado");
        filaCompletado.GetProperty("responsable").GetString().ShouldBe(AplicarHttp.NombreResponsableValido);

        var resumen = json.GetProperty("resumen");
        resumen.GetProperty("totalEnsambles").GetInt32().ShouldBeGreaterThanOrEqualTo(2);
        resumen.GetProperty("totalAplicados").GetInt32().ShouldBeGreaterThanOrEqualTo(1);
        resumen.GetProperty("totalCompletados").GetInt32().ShouldBeGreaterThanOrEqualTo(1);

        var soloCompletados = await ObtenerJsonAsync(await soloGth.GetAsync(
            $"/api/ensambles/pos/revision/historial?fechaInicio={inicio}&fechaFin={fin}&estado=Completado&tamano=100"));
        soloCompletados.GetProperty("elementos").EnumerateArray()
            .ShouldAllBe(e => e.GetProperty("estado").GetString() == "Completado");

        json.GetProperty("destinosAsignados").EnumerateArray().Select(d => d.GetProperty("idEntidad").GetInt32()).ShouldBe([Gth]);
        json.GetProperty("bodegasOrigen").GetArrayLength().ShouldBeGreaterThan(0);

        var textoCrudo = JsonSerializer.Serialize(json);
        textoCrudo.ShouldNotContain(AplicarHttp.CodigoValido);
    }

    [Fact]
    public async Task Parametros_invalidos_responden_400()
    {
        using var factory = new ApiFactoryAplicar(fixture);
        using var soloGth = Cliente(factory, TokenPruebas.GenerarTokenRevisorSoloGth());

        (await soloGth.GetAsync("/api/ensambles/pos/revision/historial?fechaInicio=2026-11-10&fechaFin=2026-11-01"))
            .StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await soloGth.GetAsync("/api/ensambles/pos/revision/historial?fechaInicio=2026-11-01&fechaFin=2026-11-30&tipoFecha=revision"))
            .StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await soloGth.GetAsync("/api/ensambles/pos/revision/historial?fechaInicio=2026-11-01&fechaFin=2026-11-30&estado=Borrador"))
            .StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Historial_solo_incluye_bodegas_del_catalogo_de_destinos()
    {
        using var factory = new ApiFactoryAplicar(fixture, entidades: new Dictionary<string, string?>
        {
            ["Origen:TiposEntidad:0"] = "4",
            ["Origen:TiposEntidad:1"] = "5",
            ["Destinos:Entidades:0"] = Gth.ToString()
        });
        using var revisor = Cliente(factory, TokenPruebas.GenerarTokenRevisor());

        var json = await ObtenerJsonAsync(await revisor.GetAsync(
            "/api/ensambles/pos/revision/historial?fechaInicio=2026-11-01&fechaFin=2026-11-30"));

        var destinosIds = json.GetProperty("destinosAsignados").EnumerateArray()
            .Select(d => d.GetProperty("idEntidad").GetInt32())
            .ToList();
        destinosIds.ShouldBe([Gth]);
        destinosIds.ShouldNotContain(ParqueCentral);

        (await revisor.GetAsync($"/api/ensambles/pos/revision/historial?fechaInicio=2026-11-01&fechaFin=2026-11-30&destinos={ParqueCentral}"))
            .StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Historial_incluye_destino_tipo_9_cuando_esta_configurado()
    {
        var hoy = DateTime.Today;
        var aplicadoDireccion = await CrearAplicadoAsync(Direccion, hoy.AddHours(8));

        using var factory = new ApiFactoryAplicar(fixture, entidades: new Dictionary<string, string?>
        {
            ["Origen:TiposEntidad:0"] = "4",
            ["Origen:TiposEntidad:1"] = "5",
            ["Destinos:Entidades:0"] = Gth.ToString(),
            ["Destinos:Entidades:1"] = Direccion.ToString()
        });
        using var revisor = Cliente(factory, TokenPruebas.GenerarTokenRevisor());

        var inicio = hoy.AddDays(-1).ToString("yyyy-MM-dd");
        var fin = hoy.AddDays(1).ToString("yyyy-MM-dd");
        var json = await ObtenerJsonAsync(await revisor.GetAsync(
            $"/api/ensambles/pos/revision/historial?fechaInicio={inicio}&fechaFin={fin}&tamano=100"));

        var destinosIds = json.GetProperty("destinosAsignados").EnumerateArray()
            .Select(d => d.GetProperty("idEntidad").GetInt32())
            .ToList();
        destinosIds.ShouldContain(Direccion);

        var ids = json.GetProperty("elementos").EnumerateArray()
            .Select(e => e.GetProperty("idEnsamblePos").GetInt32())
            .ToList();
        ids.ShouldContain(aplicadoDireccion);
    }

    [Fact]
    public async Task Filtro_por_idMotivo_configurable_no_43_ni_46_funciona_en_listado_y_en_historial()
    {
        var hoy = DateTime.Today;
        var conMotivo1116 = await CrearAplicadoAsync(Gth, hoy.AddHours(7));
        await Siembra1052.FijarMotivoAsync(Cs, conMotivo1116, 1116);
        var conMotivo43 = await CrearAplicadoAsync(Gth, hoy.AddHours(8));

        using var factory = new ApiFactoryAplicar(fixture);
        using var operador = Cliente(factory, TokenPruebas.GenerarTokenUsuarioA());
        using var soloGth = Cliente(factory, TokenPruebas.GenerarTokenRevisorSoloGth());

        var inicio = hoy.AddDays(-1).ToString("yyyy-MM-dd");
        var fin = hoy.AddDays(1).ToString("yyyy-MM-dd");

        var listado = await ObtenerJsonAsync(await operador.GetAsync(
            $"/api/ensambles/pos?fechaInicio={inicio}&fechaFin={fin}&idMotivo=1116&tamano=100"));
        var elementosListado = listado.GetProperty("elementos").EnumerateArray().ToList();
        var idsListado = elementosListado.Select(e => e.GetProperty("idEnsamblePos").GetInt32()).ToList();
        idsListado.ShouldContain(conMotivo1116);
        idsListado.ShouldNotContain(conMotivo43);
        elementosListado.Single(e => e.GetProperty("idEnsamblePos").GetInt32() == conMotivo1116)
            .GetProperty("motivo").GetString().ShouldBe("Control de Calidad DEIN");

        var historial = await ObtenerJsonAsync(await soloGth.GetAsync(
            $"/api/ensambles/pos/revision/historial?fechaInicio={inicio}&fechaFin={fin}&idMotivo=1116&tamano=100"));
        var elementosHistorial = historial.GetProperty("elementos").EnumerateArray().ToList();
        var idsHistorial = elementosHistorial.Select(e => e.GetProperty("idEnsamblePos").GetInt32()).ToList();
        idsHistorial.ShouldContain(conMotivo1116);
        idsHistorial.ShouldNotContain(conMotivo43);
        elementosHistorial.Single(e => e.GetProperty("idEnsamblePos").GetInt32() == conMotivo1116)
            .GetProperty("motivo").GetString().ShouldBe("Control de Calidad DEIN");
    }

    [Fact]
    public async Task Ordenar_historial_por_fechaCompletado_y_usuarioCompletado_responde_200()
    {
        var hoy = DateTime.Today;
        await CrearCompletadoAsync(Gth, hoy.AddHours(8));

        using var factory = new ApiFactoryAplicar(fixture);
        using var soloGth = Cliente(factory, TokenPruebas.GenerarTokenRevisorSoloGth());

        var inicio = hoy.AddDays(-1).ToString("yyyy-MM-dd");
        var fin = hoy.AddDays(1).ToString("yyyy-MM-dd");

        await ObtenerJsonAsync(await soloGth.GetAsync(
            $"/api/ensambles/pos/revision/historial?fechaInicio={inicio}&fechaFin={fin}&ordenarPor=fechaCompletado&direccion=desc"));
        await ObtenerJsonAsync(await soloGth.GetAsync(
            $"/api/ensambles/pos/revision/historial?fechaInicio={inicio}&fechaFin={fin}&ordenarPor=usuarioCompletado&direccion=asc"));
    }

    [Fact]
    public async Task Motivo_dado_de_baja_usado_en_ensamble_aparece_en_catalogo_para_filtros_y_filtra_correctamente()
    {
        var hoy = DateTime.Today;
        var conMotivoBaja = await CrearAplicadoAsync(Gth, hoy.AddHours(7));
        await Siembra1052.FijarMotivoAsync(Cs, conMotivoBaja, 44);

        using var factory = new ApiFactoryAplicar(fixture);
        using var operador = Cliente(factory, TokenPruebas.GenerarTokenUsuarioA());
        using var soloGth = Cliente(factory, TokenPruebas.GenerarTokenRevisorSoloGth());

        var catalogoActivos = await ObtenerJsonAsync(await operador.GetAsync("/api/ensambles/catalogos/motivos"));
        catalogoActivos.EnumerateArray().Select(m => m.GetProperty("idMotivo").GetInt32()).ShouldNotContain(44);

        var catalogoFiltros = await ObtenerJsonAsync(await operador.GetAsync("/api/ensambles/catalogos/motivos?soloUsados=true"));
        var idsCatalogoFiltros = catalogoFiltros.EnumerateArray().Select(m => m.GetProperty("idMotivo").GetInt32()).ToList();
        idsCatalogoFiltros.ShouldContain(44);
        idsCatalogoFiltros.ShouldNotContain(16);
        idsCatalogoFiltros.ShouldNotContain(1129);

        var inicio = hoy.AddDays(-1).ToString("yyyy-MM-dd");
        var fin = hoy.AddDays(1).ToString("yyyy-MM-dd");

        var listado = await ObtenerJsonAsync(await operador.GetAsync(
            $"/api/ensambles/pos?fechaInicio={inicio}&fechaFin={fin}&idMotivo=44&tamano=100"));
        listado.GetProperty("elementos").EnumerateArray().Select(e => e.GetProperty("idEnsamblePos").GetInt32())
            .ShouldContain(conMotivoBaja);

        var historial = await ObtenerJsonAsync(await soloGth.GetAsync(
            $"/api/ensambles/pos/revision/historial?fechaInicio={inicio}&fechaFin={fin}&idMotivo=44&tamano=100"));
        historial.GetProperty("elementos").EnumerateArray().Select(e => e.GetProperty("idEnsamblePos").GetInt32())
            .ShouldContain(conMotivoBaja);
    }
}
