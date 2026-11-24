using System.Net;
using System.Text.Json;
using Microsoft.Data.SqlClient;
using Features.Tests.Infraestructura;
using Shouldly;
using Xunit;

namespace Features.Tests.EnsambleCafeteria.Consultas;

/// <summary>Costo por renglón del detalle, tomado de las líneas del movimiento de ingreso.</summary>
[Collection("Consultas")]
public class ObtenerDetalleCostoRenglonTests(ConsultasFixture fixture)
{
    private EscenarioConsultas E => fixture.Escenario;

    [Fact]
    public async Task Los_costos_de_los_renglones_del_1052_suman_el_costo_del_encabezado()
    {
        using var client = fixture.Cliente(TokenPruebas.GenerarTokenUsuarioA());

        var respuesta = await client.GetAsync($"/api/ensambles/pos/{E.Id1052}");

        respuesta.StatusCode.ShouldBe(HttpStatusCode.OK, await respuesta.Content.ReadAsStringAsync());
        var detalle = await respuesta.JsonAsync();
        var renglones = detalle.GetProperty("renglones").EnumerateArray().ToList();
        var costos = renglones.Select(r => r.GetProperty("costo").GetDecimal()).ToList();
        costos.ShouldAllBe(c => c > 0m);

        var items = renglones.Sum(r => 1 + r.GetProperty("opciones").GetArrayLength());
        var encabezado = detalle.GetProperty("costo").GetDecimal();
        Math.Abs(costos.Sum() - encabezado).ShouldBeLessThanOrEqualTo(0.00001m * items);
        encabezado.ShouldBe(90.27024m);
    }

    [Fact]
    public async Task El_costo_del_renglon_de_un_borrador_es_null()
    {
        using var client = fixture.Cliente(TokenPruebas.GenerarTokenUsuarioA());

        var detalle = await (await client.GetAsync($"/api/ensambles/pos/{E.Id1057}")).JsonAsync();

        foreach (var renglon in detalle.GetProperty("renglones").EnumerateArray())
            renglon.GetProperty("costo").ValueKind.ShouldBe(JsonValueKind.Null);
    }

    [Fact]
    public async Task Con_dos_lineas_del_mismo_articulo_el_costo_del_renglon_usa_la_de_menor_costo()
    {
        using var client = fixture.Cliente(TokenPruebas.GenerarTokenUsuarioA());
        var antes = await (await client.GetAsync($"/api/ensambles/pos/{E.Id1052}")).JsonAsync();
        var renglon = antes.GetProperty("renglones").EnumerateArray().First();
        var idPlatillo = renglon.GetProperty("idPlatillo").GetInt32();
        var cantidad = renglon.GetProperty("cantidad").GetDecimal();
        var costoAntes = renglon.GetProperty("costo").GetDecimal();
        var idIngreso = E.Movimientos1052.IdIngreso;

        await using var conn = new SqlConnection(fixture.ConnectionString);
        await conn.OpenAsync();
        var costoOriginal = await Escalar(conn, "SELECT Costo FROM dbo.Inv_MovimientoDetalle WHERE IdMovInventario = @m AND IdArticulo = @a", idIngreso, idPlatillo);
        var costoMenor = costoOriginal / 2m;

        // El esquema real no admite duplicados por la clave primaria; se quita solo mientras dura la prueba.
        await Ejecutar(conn, "ALTER TABLE dbo.Inv_MovimientoDetalle DROP CONSTRAINT PK_Inv_MovimientoDetalle");
        try
        {
            await Ejecutar(conn,
                "INSERT INTO dbo.Inv_MovimientoDetalle (IdMovInventario, IdArticulo, Cantidad, Precio, Costo) " +
                "SELECT TOP (1) IdMovInventario, IdArticulo, Cantidad, Precio, @c FROM dbo.Inv_MovimientoDetalle WHERE IdMovInventario = @m AND IdArticulo = @a",
                idIngreso, idPlatillo, costoMenor);

            var despues = await (await client.GetAsync($"/api/ensambles/pos/{E.Id1052}")).JsonAsync();
            var costoDespues = despues.GetProperty("renglones").EnumerateArray().First().GetProperty("costo").GetDecimal();

            costoDespues.ShouldBeLessThan(costoAntes);
            Math.Abs(costoDespues - (costoAntes - cantidad * (costoOriginal - costoMenor))).ShouldBeLessThanOrEqualTo(0.0001m);
        }
        finally
        {
            await Ejecutar(conn, "DELETE FROM dbo.Inv_MovimientoDetalle WHERE IdMovInventario = @m AND IdArticulo = @a AND Costo = @c", idIngreso, idPlatillo, costoMenor);
            await Ejecutar(conn, "ALTER TABLE dbo.Inv_MovimientoDetalle ADD CONSTRAINT PK_Inv_MovimientoDetalle PRIMARY KEY CLUSTERED (IdMovInventario, IdArticulo)");
        }
    }

    private static async Task<decimal> Escalar(SqlConnection conn, string sql, int idMovimiento, int idArticulo)
    {
        await using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@m", idMovimiento);
        cmd.Parameters.AddWithValue("@a", idArticulo);
        return (decimal)(await cmd.ExecuteScalarAsync())!;
    }

    private static async Task Ejecutar(SqlConnection conn, string sql, int? idMovimiento = null, int? idArticulo = null, decimal? costo = null)
    {
        await using var cmd = new SqlCommand(sql, conn);
        if (idMovimiento is { } m) cmd.Parameters.AddWithValue("@m", m);
        if (idArticulo is { } a) cmd.Parameters.AddWithValue("@a", a);
        if (costo is { } c) cmd.Parameters.AddWithValue("@c", c);
        await cmd.ExecuteNonQueryAsync();
    }
}
