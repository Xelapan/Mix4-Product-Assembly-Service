using System.Net;
using System.Text.Json;
using Features.Tests.Infraestructura;
using Shouldly;
using Xunit;

namespace Features.Tests.EnsambleCafeteria.Consultas;

/// <summary>
/// Detalle del ensamble: <c>GET /api/ensambles/pos/{id}</c> con el 1052 del 26/10/2026
/// Cafeteria Esperanza: encabezado y sus 3 renglones con opciones. Los nombres salen de <c>Gen_Articulo</c> del contenedor.
/// </summary>
[Collection("Consultas")]
public class ObtenerDetalleTests(ConsultasFixture fixture)
{
    private EscenarioConsultas E => fixture.Escenario;

    private static (string Platillo, decimal Cantidad, string[] Opciones) Leer(JsonElement renglon) =>
        (renglon.GetProperty("platillo").GetString()!,
         renglon.GetProperty("cantidad").GetDecimal(),
         [.. renglon.GetProperty("opciones").EnumerateArray().Select(o => o.GetProperty("articulo").GetString()!).Order()]);

    private static void Comparar((string Platillo, decimal Cantidad, string[] Opciones) real, string platillo, decimal cantidad, string[] opciones)
    {
        real.Platillo.ShouldBe(platillo);
        real.Cantidad.ShouldBe(cantidad);
        real.Opciones.ShouldBe(opciones);
    }

    [Fact]
    public async Task Detalle_del_1052_trae_el_encabezado_y_los_3_renglones_con_sus_opciones()
    {
        using var client = fixture.Cliente(TokenPruebas.GenerarTokenUsuarioA());

        var respuesta = await client.GetAsync($"/api/ensambles/pos/{E.Id1052}");

        respuesta.StatusCode.ShouldBe(HttpStatusCode.OK, await respuesta.Content.ReadAsStringAsync());
        var detalle = await respuesta.JsonAsync();

        detalle.GetProperty("idEnsamblePos").GetInt32().ShouldBe(E.Id1052);
        detalle.GetProperty("idBodega").GetInt32().ShouldBe(59);
        detalle.GetProperty("bodega").GetString().ShouldBe("111CAF");
        detalle.GetProperty("fecha").GetString().ShouldBe("2026-10-26T12:40:00");
        detalle.GetProperty("usuario").GetString().ShouldBe("cajero.esperanza");
        detalle.GetProperty("idUsuarioMix3").GetString().ShouldBe(TokenPruebas.UsuarioAId);
        detalle.GetProperty("idMotivo").GetInt32().ShouldBe(43);
        detalle.GetProperty("motivo").GetString().ShouldBe("Consumo Personal");
        detalle.GetProperty("idDestino").GetInt32().ShouldBe(70373);
        detalle.GetProperty("destino").GetString().ShouldBe("GTH");
        detalle.GetProperty("estado").GetString().ShouldBe("Aplicado");
        detalle.GetProperty("observaciones").GetString().ShouldBe("Consumo Personal - Almuerzo personal turno mañana");
        detalle.GetProperty("fechaAplicado").GetString().ShouldBe("2026-10-26T12:40:00");
        detalle.GetProperty("idEnsamble").GetInt32().ShouldBeGreaterThan(0);
        detalle.GetProperty("idEgreso").GetInt32().ShouldBe(E.Movimientos1052.IdEgreso);

        var renglones = detalle.GetProperty("renglones").EnumerateArray().Select(Leer).ToList();
        renglones.Count.ShouldBe(3);

        // Orden por IdRenglon (el de captura); las opciones se comparan ordenadas por nombre.
        Comparar(renglones[0], "Pollo a la Plancha", 4m,
            ["Limonada cardamomo", "Pan con ajo", "Porcion ensalada mixta"]);
        Comparar(renglones[1], "Pollo a la Plancha", 2m,
            ["Jugo Papaya", "Pan sin mantequilla", "Porcion ensalada mixta"]);
        Comparar(renglones[2], "Chuleta Cerdo Salsa Champinon.", 2m,
            ["Arroz", "Ensalada mixta", "Limonada cardamomo", "Pan con ajo", "Pan con mantequilla"]);

        var primeraOpcion = detalle.GetProperty("renglones")[0].GetProperty("opciones")[0];
        primeraOpcion.GetProperty("idOpcionTipo").GetString().ShouldNotBeNullOrEmpty();
        primeraOpcion.GetProperty("idArticulo").GetInt32().ShouldBeGreaterThan(0);

        foreach (var opcion in detalle.GetProperty("renglones").EnumerateArray()
                     .SelectMany(r => r.GetProperty("opciones").EnumerateArray()))
            opcion.GetProperty("opcionTipo").GetString().ShouldNotBeNullOrWhiteSpace();
    }

    [Fact]
    public async Task Detalle_del_1052_trae_el_nombre_del_tipo_de_cada_opcion()
    {
        using var client = fixture.Cliente(TokenPruebas.GenerarTokenUsuarioA());

        var respuesta = await client.GetAsync($"/api/ensambles/pos/{E.Id1052}");

        respuesta.StatusCode.ShouldBe(HttpStatusCode.OK, await respuesta.Content.ReadAsStringAsync());
        var detalle = await respuesta.JsonAsync();

        var tipos = detalle.GetProperty("renglones").EnumerateArray()
            .Select(r => r.GetProperty("opciones").EnumerateArray()
                .Select(o => (Id: o.GetProperty("idOpcionTipo").GetString()!, Nombre: o.GetProperty("opcionTipo").GetString()!))
                .OrderBy(o => o.Id, StringComparer.Ordinal)
                .ToArray())
            .ToList();

        // Los nombres salen de Pos_BusquedaOpcion @TipoBusqueda = 1 con el alias del platillo (SiembraConsultas).
        tipos[0].ShouldBe([("BEBIDA", "Bebida"), ("GUARNICION_1", "Guarnicion 1"), ("PAN_16", "Pan 16")]);
        tipos[1].ShouldBe([("BEBIDA", "Bebida"), ("GUARNICION_1", "Guarnicion 1"), ("PAN_16", "Pan 16")]);
        tipos[2].ShouldBe(
        [
            ("BEBIDA_FRIA", "Bebida fria"), ("GUARNICION_1", "Guarnicion 1"), ("GUARNICION_2", "Guarnicion 2"),
            ("PAN_14", "Pan 14"), ("PAN_16", "Pan 16")
        ]);
    }

    [Fact]
    public async Task Detalle_del_1052_trae_la_observacion_sin_el_motivo_ademas_de_la_final()
    {
        using var client = fixture.Cliente(TokenPruebas.GenerarTokenUsuarioA());

        var respuesta = await client.GetAsync($"/api/ensambles/pos/{E.Id1052}");

        respuesta.StatusCode.ShouldBe(HttpStatusCode.OK, await respuesta.Content.ReadAsStringAsync());
        var detalle = await respuesta.JsonAsync();

        detalle.GetProperty("observacionTexto").GetString().ShouldBe("Almuerzo personal turno mañana");
        detalle.GetProperty("observaciones").GetString().ShouldBe("Consumo Personal - Almuerzo personal turno mañana");
    }

    [Fact]
    public async Task Detalle_de_un_ensamble_sin_observacion_trae_observacionTexto_vacio()
    {
        using var client = fixture.Cliente(TokenPruebas.GenerarTokenUsuarioA());

        var respuesta = await client.GetAsync($"/api/ensambles/pos/{E.Id1057}");

        respuesta.StatusCode.ShouldBe(HttpStatusCode.OK, await respuesta.Content.ReadAsStringAsync());
        var detalle = await respuesta.JsonAsync();

        detalle.GetProperty("observacionTexto").GetString().ShouldBe(string.Empty);
        detalle.GetProperty("observaciones").GetString().ShouldBe("Consumo Personal");
    }

    [Fact]
    public async Task Detalle_muestra_el_destino_con_su_codigo_en_mayuscula_o_el_nombre_en_mayuscula_si_no_hay_codigo()
    {
        using var client = fixture.Cliente(TokenPruebas.GenerarTokenUsuarioA());

        var conCodigo = await (await client.GetAsync($"/api/ensambles/pos/{E.IdEnsamblePosDestinoCodigoMinuscula}")).JsonAsync();
        var sinCodigo = await (await client.GetAsync($"/api/ensambles/pos/{E.IdEnsamblePosDestinoSinCodigo}")).JsonAsync();

        conCodigo.GetProperty("destino").GetString().ShouldBe("GTH-B");
        sinCodigo.GetProperty("destino").GetString().ShouldBe("DESTINO SIN CODIGO");
        conCodigo.GetProperty("bodega").GetString().ShouldBe("111CAF");
    }

    [Fact]
    public async Task Detalle_de_un_ensamble_inexistente_devuelve_404()
    {
        using var client = fixture.Cliente(TokenPruebas.GenerarTokenUsuarioA());

        var respuesta = await client.GetAsync("/api/ensambles/pos/987654");

        respuesta.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Detalle_del_aplicado_trae_el_responsable_solo_por_nombre_y_el_movimiento_del_motivo()
    {
        using var client = fixture.Cliente(TokenPruebas.GenerarTokenUsuarioA());

        var respuesta = await client.GetAsync($"/api/ensambles/pos/{E.Id1052}");

        var texto = await respuesta.Content.ReadAsStringAsync();
        respuesta.StatusCode.ShouldBe(HttpStatusCode.OK, texto);
        var detalle = JsonDocument.Parse(texto).RootElement;
        var aplicado = await ConsultasAplicar.EnsamblePosAsync(fixture.ConnectionString, E.Id1052);
        detalle.GetProperty("idResponsable").GetInt32().ShouldBe(AplicarHttp.IdResponsableValido);
        detalle.GetProperty("responsable").GetString().ShouldBe(AplicarHttp.NombreResponsableValido);
        detalle.GetProperty("idMovimientoMotivo").GetInt32().ShouldBe(aplicado.IdMovimientoMotivo!.Value);
        texto.ShouldNotContain(AplicarHttp.CodigoValido);
    }

    [Theory]
    [InlineData(false)]   // aplicado sin responsable registrado
    [InlineData(true)]    // borrador
    public async Task Detalle_sin_responsable_ni_movimiento_del_motivo_los_trae_en_null(bool borrador)
    {
        using var client = fixture.Cliente(TokenPruebas.GenerarTokenUsuarioA());

        var respuesta = await client.GetAsync($"/api/ensambles/pos/{(borrador ? E.Id1057 : E.Id1048)}");

        respuesta.StatusCode.ShouldBe(HttpStatusCode.OK, await respuesta.Content.ReadAsStringAsync());
        var detalle = await respuesta.JsonAsync();
        detalle.GetProperty("idResponsable").ValueKind.ShouldBe(JsonValueKind.Null);
        detalle.GetProperty("responsable").ValueKind.ShouldBe(JsonValueKind.Null);
        detalle.GetProperty("idMovimientoMotivo").ValueKind.ShouldBe(JsonValueKind.Null);
    }}
