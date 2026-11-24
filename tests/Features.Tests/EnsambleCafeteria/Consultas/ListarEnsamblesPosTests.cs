using System.Net;
using System.Text.Json;
using Features.Tests.Infraestructura;
using Shouldly;
using Xunit;

namespace Features.Tests.EnsambleCafeteria.Consultas;

/// <summary>
/// Listado de ensambles: <c>GET /api/ensambles/pos</c>. Escenario del 26/10/2026 en Cafeteria
/// Esperanza: el 1052 aplicado (12:40), «1048» aplicado (07:55) y «1057» borrador (16:10); más un ensamble de Parque Central.
/// </summary>
[Collection("Consultas")]
public class ListarEnsamblesPosTests(ConsultasFixture fixture)
{
    private const string Dia = "fechaInicio=2026-10-26&fechaFin=2026-10-26";

    private EscenarioConsultas E => fixture.Escenario;

    private async Task<JsonElement> ListarAsync(string? token, string consulta, HttpStatusCode esperado = HttpStatusCode.OK)
    {
        using var client = fixture.Cliente(token);
        var respuesta = await client.GetAsync($"/api/ensambles/pos?{consulta}");
        respuesta.StatusCode.ShouldBe(esperado, await respuesta.Content.ReadAsStringAsync());
        return await respuesta.JsonAsync();
    }

    private static int[] Ids(JsonElement pagina) =>
        [.. pagina.GetProperty("elementos").EnumerateArray().Select(e => e.GetProperty("idEnsamblePos").GetInt32())];

    [Fact]
    public async Task Listar_26_10_2026_en_Esperanza_devuelve_1057_1052_1048_con_todas_las_columnas()
    {
        var pagina = await ListarAsync(TokenPruebas.GenerarTokenUsuarioA(), Dia);

        pagina.GetProperty("pagina").GetInt32().ShouldBe(1);
        pagina.GetProperty("tamano").GetInt32().ShouldBe(20);
        pagina.GetProperty("total").GetInt32().ShouldBe(3);
        Ids(pagina).ShouldBe([E.Id1057, E.Id1052, E.Id1048]);

        var elementos = pagina.GetProperty("elementos").EnumerateArray().ToList();

        var d1052 = elementos[1];
        d1052.GetProperty("idBodega").GetInt32().ShouldBe(59);
        d1052.GetProperty("bodega").GetString().ShouldBe("111CAF");
        d1052.GetProperty("fecha").GetString().ShouldBe("2026-10-26T12:40:00");
        d1052.GetProperty("usuario").GetString().ShouldBe("cajero.esperanza");
        d1052.GetProperty("idUsuarioMix3").GetString().ShouldBe(TokenPruebas.UsuarioAId);
        d1052.GetProperty("idMotivo").GetInt32().ShouldBe(43);
        d1052.GetProperty("motivo").GetString().ShouldBe("Consumo Personal");
        d1052.GetProperty("idDestino").GetInt32().ShouldBe(70373);
        d1052.GetProperty("destino").GetString().ShouldBe("GTH");
        d1052.GetProperty("renglones").GetInt32().ShouldBe(3);
        d1052.GetProperty("costo").GetDecimal().ShouldBe(90.27024m);
        d1052.GetProperty("estado").GetString().ShouldBe("Aplicado");
        d1052.GetProperty("idEgreso").GetInt32().ShouldBe(E.Movimientos1052.IdEgreso);
        d1052.GetProperty("idIngreso").GetInt32().ShouldBe(E.Movimientos1052.IdIngreso);
        d1052.GetProperty("idRecepcion").GetInt32().ShouldBe(E.Movimientos1052.IdRecepcion);
        d1052.GetProperty("idEntrega").GetInt32().ShouldBe(E.Movimientos1052.IdEntrega);

        var d1057 = elementos[0];
        d1057.GetProperty("estado").GetString().ShouldBe("Borrador");
        d1057.GetProperty("usuario").GetString().ShouldBe("cajero2.esperanza");
        d1057.GetProperty("renglones").GetInt32().ShouldBe(2);
        d1057.GetProperty("costo").ValueKind.ShouldBe(JsonValueKind.Null);
        foreach (var campo in new[] { "idEgreso", "idIngreso", "idRecepcion", "idEntrega" })
            d1057.GetProperty(campo).ValueKind.ShouldBe(JsonValueKind.Null);

        var d1048 = elementos[2];
        d1048.GetProperty("estado").GetString().ShouldBe("Aplicado");
        d1048.GetProperty("costo").GetDecimal().ShouldBe(61.40000m);
        d1048.GetProperty("idMotivo").GetInt32().ShouldBe(46);
        d1048.GetProperty("renglones").GetInt32().ShouldBe(5);
    }

    [Fact]
    public async Task Filtro_por_estado_Borrador_deja_solo_el_1057() =>
        Ids(await ListarAsync(TokenPruebas.GenerarTokenUsuarioA(), $"{Dia}&estado=Borrador")).ShouldBe([E.Id1057]);

    [Theory]
    [InlineData("d4444444-4444-4444-4444-444444444444")]
    [InlineData("D4444444-4444-4444-4444-444444444444")]
    public async Task Filtro_por_idUsuarioMix3_deja_solo_el_1057_aunque_venga_en_mayusculas(string idUsuario) =>
        Ids(await ListarAsync(TokenPruebas.GenerarTokenUsuarioA(), $"{Dia}&idUsuarioMix3={idUsuario}")).ShouldBe([E.Id1057]);

    [Fact]
    public async Task Filtro_por_idMotivo_46_deja_solo_el_1048() =>
        Ids(await ListarAsync(TokenPruebas.GenerarTokenUsuarioA(), $"{Dia}&idMotivo=46")).ShouldBe([E.Id1048]);

    [Fact]
    public async Task Filtro_por_idDestino_70373_deja_solo_el_1052() =>
        Ids(await ListarAsync(TokenPruebas.GenerarTokenUsuarioA(), $"{Dia}&idDestino=70373")).ShouldBe([E.Id1052]);

    [Fact]
    public async Task Filtro_por_rango_de_costo_90_a_91_deja_solo_el_1052() =>
        Ids(await ListarAsync(TokenPruebas.GenerarTokenUsuarioA(), $"{Dia}&costoMin=90&costoMax=91")).ShouldBe([E.Id1052]);

    [Fact]
    public async Task Filtro_por_renglonesMin_5_deja_solo_el_1048() =>
        Ids(await ListarAsync(TokenPruebas.GenerarTokenUsuarioA(), $"{Dia}&renglonesMin=5")).ShouldBe([E.Id1048]);

    [Fact]
    public async Task Filtro_por_idMovimiento_egreso_del_1052_deja_solo_el_1052() =>
        Ids(await ListarAsync(TokenPruebas.GenerarTokenUsuarioA(), $"{Dia}&idMovimiento={E.Movimientos1052.IdEgreso}"))
            .ShouldBe([E.Id1052]);

    [Fact]
    public async Task Filtro_por_idEnsamblePos_deja_solo_el_1052() =>
        Ids(await ListarAsync(TokenPruebas.GenerarTokenUsuarioA(), $"{Dia}&idEnsamblePos={E.Id1052}")).ShouldBe([E.Id1052]);

    [Fact]
    public async Task Paginacion_tamano_2_pagina_2_devuelve_un_elemento_y_total_3()
    {
        var pagina = await ListarAsync(TokenPruebas.GenerarTokenUsuarioA(), $"{Dia}&tamano=2&pagina=2");

        pagina.GetProperty("total").GetInt32().ShouldBe(3);
        pagina.GetProperty("pagina").GetInt32().ShouldBe(2);
        pagina.GetProperty("tamano").GetInt32().ShouldBe(2);
        Ids(pagina).ShouldBe([E.Id1048]);
    }

    [Fact]
    public async Task Usuario_sin_asignaciones_con_bodegas_59_y_269_ve_los_ensambles_de_las_dos()
    {
        var pagina = await ListarAsync(TokenPruebas.GenerarTokenUsuarioSinBodegas(), $"{Dia}&bodegas=59&bodegas=269");

        pagina.GetProperty("total").GetInt32().ShouldBe(4);
        // Orden por fecha descendente: 1057 (16:10), 1052 (12:40), Parque Central (09:30), 1048 (07:55).
        Ids(pagina).ShouldBe([E.Id1057, E.Id1052, E.IdParqueCentral, E.Id1048]);
    }

    [Fact]
    public async Task Bodega_y_destino_se_muestran_con_el_codigo_en_mayuscula_o_el_nombre_en_mayuscula_si_no_hay_codigo()
    {
        var pagina = await ListarAsync(TokenPruebas.GenerarTokenUsuarioA(), "fechaInicio=2026-10-20&fechaFin=2026-10-20");

        Ids(pagina).ShouldBe([E.IdEnsamblePosDestinoSinCodigo, E.IdEnsamblePosDestinoCodigoMinuscula]);
        var elementos = pagina.GetProperty("elementos").EnumerateArray().ToList();
        elementos[0].GetProperty("destino").GetString().ShouldBe("DESTINO SIN CODIGO");
        elementos[1].GetProperty("destino").GetString().ShouldBe("GTH-B");
        elementos.ShouldAllBe(e => e.GetProperty("bodega").GetString() == "111CAF");
    }

    [Fact]
    public async Task Ensamble_de_Parque_Central_con_usuario_sin_fila_en_aspnet_Users_muestra_su_id_en_lugar_del_nombre()
    {
        var pagina = await ListarAsync(TokenPruebas.GenerarTokenUsuarioB(), Dia);

        var parque = pagina.GetProperty("elementos").EnumerateArray().ShouldHaveSingleItem();
        parque.GetProperty("idEnsamblePos").GetInt32().ShouldBe(E.IdParqueCentral);
        parque.GetProperty("idBodega").GetInt32().ShouldBe(269);
        parque.GetProperty("usuario").GetString().ShouldBe(TokenPruebas.UsuarioBId);
        parque.GetProperty("bodega").GetString().ShouldBe("101CAF");
        parque.GetProperty("destino").GetString().ShouldBe("TIENDA");
    }

    /// <summary>los filtros por destino y motivo (objetos de valor convertidos) se traducen al WHERE, sin evaluar en cliente.</summary>
    [Fact]
    public async Task Filtros_de_destino_y_motivo_viajan_en_el_WHERE_del_SQL()
    {
        fixture.Factory.Sql.Limpiar();

        var pagina = await ListarAsync(TokenPruebas.GenerarTokenUsuarioA(), $"{Dia}&idDestino=70373&idMotivo=43");
        Ids(pagina).ShouldBe([E.Id1052]);

        var consultasDeEnsamblesPos = fixture.Factory.Sql.Comandos
            .Where(c => c.Contains("[Pro_EnsambleCaf]") && c.Contains("WHERE"))
            .ToList();
        consultasDeEnsamblesPos.ShouldNotBeEmpty();
        foreach (var sql in consultasDeEnsamblesPos)
        {
            var where = sql[sql.IndexOf("WHERE", StringComparison.Ordinal)..];
            where.ShouldContain("[IdDestino] =", Case.Sensitive, sql);
            where.ShouldContain("[IdMotivo] =", Case.Sensitive, sql);
        }
    }

    [Fact]
    public async Task Listar_trae_el_responsable_solo_por_nombre_y_el_movimiento_del_motivo_en_los_aplicados()
    {
        using var client = fixture.Cliente(TokenPruebas.GenerarTokenUsuarioA());
        var respuesta = await client.GetAsync($"/api/ensambles/pos?{Dia}");
        var texto = await respuesta.Content.ReadAsStringAsync();
        respuesta.StatusCode.ShouldBe(HttpStatusCode.OK, texto);

        var elementos = JsonDocument.Parse(texto).RootElement.GetProperty("elementos").EnumerateArray()
            .ToDictionary(e => e.GetProperty("idEnsamblePos").GetInt32());

        var d1052 = elementos[E.Id1052];
        var aplicado = await ConsultasAplicar.EnsamblePosAsync(fixture.ConnectionString, E.Id1052);
        d1052.GetProperty("idResponsable").GetInt32().ShouldBe(AplicarHttp.IdResponsableValido);
        d1052.GetProperty("responsable").GetString().ShouldBe(AplicarHttp.NombreResponsableValido);
        d1052.GetProperty("idMovimientoMotivo").GetInt32().ShouldBe(aplicado.IdMovimientoMotivo!.Value);
        texto.ShouldNotContain(AplicarHttp.CodigoValido);

        foreach (var id in new[] { E.Id1048, E.Id1057 })
        {
            elementos[id].GetProperty("idResponsable").ValueKind.ShouldBe(JsonValueKind.Null);
            elementos[id].GetProperty("responsable").ValueKind.ShouldBe(JsonValueKind.Null);
            elementos[id].GetProperty("idMovimientoMotivo").ValueKind.ShouldBe(JsonValueKind.Null);
        }
    }}
