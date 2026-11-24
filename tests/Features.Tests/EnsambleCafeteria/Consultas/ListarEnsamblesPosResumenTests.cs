using System.Net;
using System.Text.Json;
using Features.Tests.Infraestructura;
using Shouldly;
using Xunit;

namespace Features.Tests.EnsambleCafeteria.Consultas;

/// <summary>
/// <c>resumen</c> del listado: borradores, aplicados y costo aplicado sobre el filtro completo (no la página).
/// Escenario del 26/10/2026: en Esperanza el 1057 borrador y los aplicados 1052 (90.27024) y «1048» (61.40000);
/// Parque Central aporta un aplicado de 18.39096.
/// </summary>
[Collection("Consultas")]
public class ListarEnsamblesPosResumenTests(ConsultasFixture fixture)
{
    private const string Dia = "fechaInicio=2026-10-26&fechaFin=2026-10-26";

    private EscenarioConsultas E => fixture.Escenario;

    private async Task<JsonElement> ListarAsync(string consulta, string? token = null)
    {
        using var client = fixture.Cliente(token ?? TokenPruebas.GenerarTokenUsuarioA());
        var respuesta = await client.GetAsync($"/api/ensambles/pos?{consulta}");
        respuesta.StatusCode.ShouldBe(HttpStatusCode.OK, await respuesta.Content.ReadAsStringAsync());
        return await respuesta.JsonAsync();
    }

    private static void VerificarResumen(JsonElement pagina, int borradores, int aplicados, decimal costoAplicado)
    {
        var resumen = pagina.GetProperty("resumen");
        resumen.GetProperty("totalBorradores").GetInt32().ShouldBe(borradores);
        resumen.GetProperty("totalAplicados").GetInt32().ShouldBe(aplicados);
        resumen.GetProperty("costoAplicado").GetDecimal().ShouldBe(costoAplicado);
    }

    [Fact]
    public async Task Resumen_del_dia_en_Esperanza_cuenta_borradores_y_aplicados_y_suma_el_costo_de_los_aplicados()
    {
        var pagina = await ListarAsync(Dia);

        pagina.GetProperty("total").GetInt32().ShouldBe(3);
        VerificarResumen(pagina, borradores: 1, aplicados: 2, costoAplicado: 151.67024m);
    }

    [Fact]
    public async Task Resumen_cubre_el_filtro_completo_aunque_la_pagina_traiga_un_solo_elemento()
    {
        var pagina = await ListarAsync($"{Dia}&tamano=1&pagina=3");

        pagina.GetProperty("elementos").GetArrayLength().ShouldBe(1);
        pagina.GetProperty("total").GetInt32().ShouldBe(3);
        VerificarResumen(pagina, borradores: 1, aplicados: 2, costoAplicado: 151.67024m);
    }

    [Fact]
    public async Task Resumen_de_varias_bodegas_suma_tambien_los_aplicados_de_Parque_Central()
    {
        var pagina = await ListarAsync($"{Dia}&bodegas=59&bodegas=269", TokenPruebas.GenerarTokenUsuarioSinBodegas());

        VerificarResumen(pagina, borradores: 1, aplicados: 3, costoAplicado: 170.06120m);
    }

    [Theory]
    [InlineData("estado=Aplicado", 0, 2, 151.67024)]
    [InlineData("estado=Borrador", 1, 0, 0)]
    [InlineData("idDestino=70373", 0, 1, 90.27024)]
    [InlineData("idMotivo=46", 0, 1, 61.4)]
    [InlineData("costoMin=90&costoMax=91", 0, 1, 90.27024)]
    [InlineData("renglonesMin=5", 0, 1, 61.4)]
    public async Task Resumen_aplica_los_mismos_filtros_que_el_listado(string filtro, int borradores, int aplicados, double costo)
    {
        var pagina = await ListarAsync($"{Dia}&{filtro}");

        VerificarResumen(pagina, borradores, aplicados, (decimal)costo);
    }

    [Fact]
    public async Task Resumen_sin_ensambles_en_el_filtro_es_cero()
    {
        var pagina = await ListarAsync("fechaInicio=2020-01-01&fechaFin=2020-01-02");

        pagina.GetProperty("total").GetInt32().ShouldBe(0);
        VerificarResumen(pagina, borradores: 0, aplicados: 0, costoAplicado: 0m);
    }

    [Fact]
    public async Task Resumen_con_un_motivo_inexistente_es_cero()
    {
        var pagina = await ListarAsync($"{Dia}&idMotivo=999999");

        pagina.GetProperty("total").GetInt32().ShouldBe(0);
        VerificarResumen(pagina, borradores: 0, aplicados: 0, costoAplicado: 0m);
    }

    [Fact]
    public async Task Resumen_se_calcula_con_una_consulta_agregada_por_estado_en_SQL()
    {
        fixture.Factory.Sql.Limpiar();

        var pagina = await ListarAsync($"{Dia}&idDestino=70373");
        VerificarResumen(pagina, borradores: 0, aplicados: 1, costoAplicado: 90.27024m);

        var agregadas = fixture.Factory.Sql.Comandos
            .Where(c => c.Contains("[Pro_EnsambleCaf]") && c.Contains("GROUP BY"))
            .ToList();
        var agregada = agregadas.ShouldHaveSingleItem();
        agregada.ShouldContain("SUM(", Case.Sensitive, agregada);
        agregada.ShouldContain("[IdDestino] =", Case.Sensitive, agregada);
    }
}
