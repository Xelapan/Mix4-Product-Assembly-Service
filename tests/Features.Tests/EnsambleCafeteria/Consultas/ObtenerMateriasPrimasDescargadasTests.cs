using System.Net;
using System.Text.Json;
using Domain.Tests.Datos;
using Features.Tests.Infraestructura;
using Shouldly;
using Xunit;

namespace Features.Tests.EnsambleCafeteria.Consultas;

/// <summary>
/// Materias primas descargadas: <c>GET /api/ensambles/pos/{id}/materias-primas</c>. Las 14
/// líneas del egreso 23 del 1052 y su total.
/// </summary>
[Collection("Consultas")]
public class ObtenerMateriasPrimasDescargadasTests(ConsultasFixture fixture)
{
    private EscenarioConsultas E => fixture.Escenario;

    private async Task<JsonElement> ObtenerAsync(int idEnsamblePos, string? token = null)
    {
        using var client = fixture.Cliente(token ?? TokenPruebas.GenerarTokenUsuarioA());
        var respuesta = await client.GetAsync($"/api/ensambles/pos/{idEnsamblePos}/materias-primas");
        respuesta.StatusCode.ShouldBe(HttpStatusCode.OK, await respuesta.Content.ReadAsStringAsync());
        return await respuesta.JsonAsync();
    }

    [Fact]
    public async Task Materias_primas_del_1052_son_14_lineas_con_monto_A5_y_total_90_27025()
    {
        var resultado = await ObtenerAsync(E.Id1052);

        resultado.GetProperty("idEnsamblePos").GetInt32().ShouldBe(E.Id1052);
        resultado.GetProperty("idEgreso").GetInt32().ShouldBe(E.Movimientos1052.IdEgreso);
        resultado.GetProperty("descargado").GetBoolean().ShouldBeTrue();

        var lineas = resultado.GetProperty("lineas").EnumerateArray().ToList();
        lineas.Count.ShouldBe(14);

        var pechuga = lineas.Single(l => l.GetProperty("idArticulo").GetInt32() == EnsamblePos1052.Pechuga);
        pechuga.GetProperty("articulo").GetString().ShouldBe("pechuga pollo bandeja");
        pechuga.GetProperty("unidad").GetString().ShouldBe("libra");
        pechuga.GetProperty("cantidad").GetDecimal().ShouldBe(1.21860m);
        pechuga.GetProperty("costo").GetDecimal().ShouldBe(24.35200m);
        pechuga.GetProperty("monto").GetDecimal().ShouldBe(29.67535m);

        var pan = lineas.Single(l => l.GetProperty("idArticulo").GetInt32() == EnsamblePos1052.PanQ050);
        pan.GetProperty("unidad").GetString().ShouldBe("unidad");
        pan.GetProperty("cantidad").GetDecimal().ShouldBe(24.00000m);
        pan.GetProperty("costo").GetDecimal().ShouldBe(0.20328m);
        pan.GetProperty("monto").GetDecimal().ShouldBe(4.87872m);

        // Cada línea trae unidad no vacía y monto = A5(cantidad × costo); el total es la suma de los montos.
        foreach (var linea in lineas)
        {
            linea.GetProperty("unidad").GetString().ShouldNotBeNullOrWhiteSpace();
            var cantidad = linea.GetProperty("cantidad").GetDecimal();
            var costo = linea.GetProperty("costo").GetDecimal();
            linea.GetProperty("monto").GetDecimal()
                .ShouldBe(Math.Round(cantidad * costo, 5, MidpointRounding.AwayFromZero), linea.ToString());
        }
        resultado.GetProperty("total").GetDecimal().ShouldBe(90.27025m);
        lineas.Sum(l => l.GetProperty("monto").GetDecimal()).ShouldBe(90.27025m);
    }

    [Fact]
    public async Task Materias_primas_de_un_borrador_no_estan_descargadas_y_el_total_es_cero()
    {
        var resultado = await ObtenerAsync(E.Id1057);

        resultado.GetProperty("idEnsamblePos").GetInt32().ShouldBe(E.Id1057);
        resultado.GetProperty("idEgreso").ValueKind.ShouldBe(JsonValueKind.Null);
        resultado.GetProperty("descargado").GetBoolean().ShouldBeFalse();
        resultado.GetProperty("lineas").GetArrayLength().ShouldBe(0);
        resultado.GetProperty("total").GetDecimal().ShouldBe(0.00000m);
    }
}
