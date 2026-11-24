using System.Net;
using System.Text.Json;
using Features.Tests.Infraestructura;
using Shouldly;
using Xunit;

namespace Features.Tests.EnsambleCafeteria.Consultas;

/// <summary>
/// Filtro <c>usuario</c> del listado: el texto debe estar contenido en el <c>UserName</c> de Mix3 del creador del
/// ensamble. Usuarios del escenario: «cajero.esperanza» (1052 y «1048») y «cajero2.esperanza» (1057).
/// </summary>
[Collection("Consultas")]
public class ListarEnsamblesPosUsuarioTests(ConsultasFixture fixture)
{
    private const string Dia = "fechaInicio=2026-10-26&fechaFin=2026-10-26";

    private EscenarioConsultas E => fixture.Escenario;

    private async Task<HttpResponseMessage> PedirAsync(string consulta)
    {
        using var client = fixture.Cliente(TokenPruebas.GenerarTokenUsuarioA());
        return await client.GetAsync($"/api/ensambles/pos?{consulta}");
    }

    private async Task<JsonElement> ListarAsync(string consulta)
    {
        var respuesta = await PedirAsync(consulta);
        respuesta.StatusCode.ShouldBe(HttpStatusCode.OK, await respuesta.Content.ReadAsStringAsync());
        return await respuesta.JsonAsync();
    }

    private static int[] Ids(JsonElement pagina) =>
        [.. pagina.GetProperty("elementos").EnumerateArray().Select(e => e.GetProperty("idEnsamblePos").GetInt32())];

    [Fact]
    public async Task Usuario_con_parte_del_nombre_deja_solo_los_ensambles_de_ese_usuario() =>
        Ids(await ListarAsync($"{Dia}&usuario=cajero2")).ShouldBe([E.Id1057]);

    [Fact]
    public async Task Usuario_compartido_por_varios_nombres_trae_los_ensambles_de_todos()
    {
        var pagina = await ListarAsync($"{Dia}&usuario=esperanza");

        Ids(pagina).ShouldBe([E.Id1057, E.Id1052, E.Id1048]);
    }

    [Fact]
    public async Task Usuario_no_distingue_mayusculas_de_minusculas() =>
        Ids(await ListarAsync($"{Dia}&usuario=CAJERO.ESP")).ShouldBe([E.Id1052, E.Id1048]);

    [Fact]
    public async Task Usuario_se_recorta_antes_de_filtrar() =>
        Ids(await ListarAsync($"{Dia}&usuario=%20cajero2%20")).ShouldBe([E.Id1057]);

    [Fact]
    public async Task Usuario_sin_coincidencias_devuelve_pagina_vacia_y_resumen_en_cero()
    {
        var pagina = await ListarAsync($"{Dia}&usuario=nadie");

        pagina.GetProperty("total").GetInt32().ShouldBe(0);
        pagina.GetProperty("elementos").GetArrayLength().ShouldBe(0);
        pagina.GetProperty("resumen").GetProperty("totalAplicados").GetInt32().ShouldBe(0);
    }

    [Theory]
    [InlineData("%25")]
    [InlineData("cajero_")]
    public async Task Usuario_con_comodines_de_LIKE_se_busca_como_texto_literal(string usuario) =>
        Ids(await ListarAsync($"{Dia}&usuario={usuario}")).ShouldBeEmpty();

    [Fact]
    public async Task Usuario_se_combina_con_estado_y_con_el_resumen()
    {
        var aplicados = await ListarAsync($"{Dia}&usuario=cajero&estado=Aplicado");
        Ids(aplicados).ShouldBe([E.Id1052, E.Id1048]);
        aplicados.GetProperty("resumen").GetProperty("costoAplicado").GetDecimal().ShouldBe(151.67024m);

        var delSegundoCajero = await ListarAsync($"{Dia}&usuario=cajero2");
        delSegundoCajero.GetProperty("resumen").GetProperty("totalBorradores").GetInt32().ShouldBe(1);
        delSegundoCajero.GetProperty("resumen").GetProperty("totalAplicados").GetInt32().ShouldBe(0);

        Ids(await ListarAsync($"{Dia}&usuario=cajero2&estado=Aplicado")).ShouldBeEmpty();
        Ids(await ListarAsync($"{Dia}&usuario=cajero.esp&idDestino=70373")).ShouldBe([E.Id1052]);
    }

    [Fact]
    public async Task Usuario_viaja_en_el_WHERE_del_SQL_y_no_se_filtra_en_memoria()
    {
        fixture.Factory.Sql.Limpiar();

        Ids(await ListarAsync($"{Dia}&usuario=cajero2")).ShouldBe([E.Id1057]);

        var consultas = fixture.Factory.Sql.Comandos
            .Where(c => c.Contains("[Pro_EnsambleCaf]") && c.Contains("WHERE"))
            .ToList();
        consultas.ShouldNotBeEmpty();
        foreach (var sql in consultas)
        {
            var where = sql[sql.IndexOf("WHERE", StringComparison.Ordinal)..];
            where.ShouldContain("aspnet_Users", Case.Sensitive, sql);
            where.ShouldContain("LIKE", Case.Sensitive, sql);
        }
    }

    [Fact]
    public async Task Usuario_de_100_caracteres_es_valido_incluso_con_espacios_alrededor()
    {
        var cien = new string('a', 100);

        (await PedirAsync($"{Dia}&usuario={cien}")).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await PedirAsync($"{Dia}&usuario=%20%20{cien}%20%20")).StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Usuario_de_mas_de_100_caracteres_devuelve_400()
    {
        var respuesta = await PedirAsync($"{Dia}&usuario={new string('a', 101)}");

        respuesta.StatusCode.ShouldBe(HttpStatusCode.BadRequest, await respuesta.Content.ReadAsStringAsync());
    }
}
