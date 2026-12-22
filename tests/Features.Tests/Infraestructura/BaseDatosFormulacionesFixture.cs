using System.Globalization;
using System.Text;
using Microsoft.Data.SqlClient;
using Xunit;

namespace Features.Tests.Infraestructura;

/// <summary>
/// <see cref="BaseDatosFixture"/> más lo que necesita el adaptador real de fórmulas: un <c>Pro_ObtenerFormulacion</c>
/// de pruebas que devuelve los insumos del 1053 (<see cref="Datos1053.Formulaciones"/>) escalados por la cantidad pedida,
/// y las filas de <c>Gen_Articulo</c> y <c>Pro_Formulacion</c> que el conteo de fórmulas autorizadas exige. El SP real de Mix3
/// no existe en el contenedor; la forma de sus columnas es la que lee <c>LineaFormulacion</c>.
/// </summary>
public sealed class BaseDatosFormulacionesFixture : BaseDatosFixture, IAsyncLifetime
{
    /// <summary>Artículo con dos fórmulas autorizadas (error de configuración).</summary>
    public const int ArticuloConDosFormulas = 80701;

    /// <summary>Artículo con una fórmula autorizada pero dado de baja: no cuenta.</summary>
    public const int ArticuloDeBaja = 80702;

    /// <summary>Artículo sin ninguna fórmula.</summary>
    public const int ArticuloSinFormula = 80703;

    /// <summary>Artículo activo con un insumo activo y un insumo dado de baja.</summary>
    public const int ArticuloConInsumoDeBaja = 80704;
    public const int InsumoActivoDePrueba = 80705;
    public const int InsumoDeBajaDePrueba = 80706;

    public new async Task InitializeAsync()
    {
        await base.InitializeAsync();

        await using var conn = new SqlConnection(ConnectionString);
        await conn.OpenAsync();

        await EjecutarAsync(conn, ScriptProcedimiento());
        await EjecutarAsync(conn, ScriptArticulosYFormulas());
    }

    private static async Task EjecutarAsync(SqlConnection conn, string sql)
    {
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        await cmd.ExecuteNonQueryAsync();
    }

    private static string Literal(string texto) => "N'" + texto.Replace("'", "''") + "'";

    private static string ScriptProcedimiento()
    {
        var filas = Datos1053.Formulaciones
            .SelectMany(f => f.Value.Insumos.Select(i => (IdArticulo: f.Key, Insumo: i)))
            .Select(x => string.Create(CultureInfo.InvariantCulture,
                $"({x.IdArticulo}, {x.Insumo.IdArticulo}, {Literal(x.Insumo.Nombre)}, {x.Insumo.Cantidad.Valor}, " +
                $"{x.Insumo.Costo.Valor}, {(x.Insumo.Gasto ? 1 : 0)}, 1, {Datos1053.CantidadReferencia[x.IdArticulo]})"))
            .Concat([
                $"({ArticuloConInsumoDeBaja}, {InsumoActivoDePrueba}, N'Insumo activo prueba', 2.00000, 1.50000, 0, 1, 1.00000)",
                $"({ArticuloConInsumoDeBaja}, {InsumoDeBajaDePrueba}, N'Insumo baja prueba', 3.00000, 4.00000, 0, 1, 1.00000)",
            ]);

        return $"""
            CREATE OR ALTER PROCEDURE dbo.Pro_ObtenerFormulacion @IdArticulo int, @Cantidad decimal(18,5)
            AS
            BEGIN
                SET NOCOUNT ON;
                SELECT v.IdItemMP, v.ItemMp,
                       CAST(CAST(v.CantidadMP AS decimal(28,10)) * @Cantidad / CAST(v.CantRef AS decimal(28,10)) AS decimal(18,5)) AS CantidadMP,
                       CAST(v.Costo AS decimal(18,5)) AS Costo, CAST(v.Gasto AS bit) AS Gasto,
                       CAST(v.ControlExistencias AS bit) AS ControlExistencias
                FROM (VALUES {string.Join(",\n               ", filas)})
                     AS v(IdArticulo, IdItemMP, ItemMp, CantidadMP, Costo, Gasto, ControlExistencias, CantRef)
                WHERE v.IdArticulo = @IdArticulo;
            END
            """;
    }

    private static string ScriptArticulosYFormulas()
    {
        var conFormula = Datos1053.Formulaciones
            .Where(f => f.Value.FormulasAutorizadas == 1)
            .Select(f => f.Key)
            .ToList();

        var sql = new StringBuilder();
        foreach (var id in conFormula.Concat([ArticuloConDosFormulas, ArticuloDeBaja, ArticuloSinFormula, ArticuloConInsumoDeBaja]))
        {
            sql.AppendLine(string.Create(CultureInfo.InvariantCulture, $"""
                IF NOT EXISTS (SELECT 1 FROM dbo.Gen_Articulo WHERE IdArticulo = {id})
                    INSERT INTO dbo.Gen_Articulo (IdArticulo, Codigo, Nombre, Costo, Precio, Debaja)
                    VALUES ({id}, '{id}', 'Articulo {id}', 0, 0, {(id == ArticuloDeBaja ? "GETDATE()" : "NULL")});
                """));
        }

        sql.AppendLine(string.Create(CultureInfo.InvariantCulture, $"""
            IF NOT EXISTS (SELECT 1 FROM dbo.Gen_Articulo WHERE IdArticulo = {InsumoActivoDePrueba})
                INSERT INTO dbo.Gen_Articulo (IdArticulo, Codigo, Nombre, Costo, Precio, Debaja)
                VALUES ({InsumoActivoDePrueba}, '{InsumoActivoDePrueba}', 'Insumo activo prueba', 1.50, 2.50, NULL);
            IF NOT EXISTS (SELECT 1 FROM dbo.Gen_Articulo WHERE IdArticulo = {InsumoDeBajaDePrueba})
                INSERT INTO dbo.Gen_Articulo (IdArticulo, Codigo, Nombre, Costo, Precio, Debaja)
                VALUES ({InsumoDeBajaDePrueba}, '{InsumoDeBajaDePrueba}', 'Insumo baja prueba', 4.00, 5.00, GETDATE());
            """));

        foreach (var id in conFormula.Concat([ArticuloConInsumoDeBaja]))
        {
            sql.AppendLine(string.Create(CultureInfo.InvariantCulture, $"""
                IF NOT EXISTS (SELECT 1 FROM dbo.Pro_Formulacion WHERE IdArticulo = {id})
                    INSERT INTO dbo.Pro_Formulacion (IdArticulo, IdEstado, Debaja) VALUES ({id}, 4, NULL);
                """));
        }

        sql.AppendLine($"""
            INSERT INTO dbo.Pro_Formulacion (IdArticulo, IdEstado, Debaja)
            VALUES ({ArticuloConDosFormulas}, 4, NULL), ({ArticuloConDosFormulas}, 4, NULL), ({ArticuloDeBaja}, 4, NULL);
            """);
        return sql.ToString();
    }
}
