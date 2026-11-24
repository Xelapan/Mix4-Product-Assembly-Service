using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;
using Xunit;

namespace Features.Tests.Infraestructura;

/// <summary>
/// Fixture: reutiliza el arranque de <see cref="BaseDatosFixture"/> (contenedor, esquema mínimo y
/// migraciones propias) y además carga el script de esquema 004 con las tablas compartidas de MIX3 que escribe la
/// aplicación del ensamble (Inv_Movimiento, Inv_MovimientoDetalle, Inv_Existencias con su trigger, Pro_Ensamble e
/// Inv_BitacoraExistenciasNegativas). Solo Testcontainers; nunca una base real.
/// </summary>
public class BaseDatos004Fixture : BaseDatosFixture, IAsyncLifetime
{
    /// <summary>
    /// Las migraciones propias no tocan tablas compartidas de MIX3 (Up/Down vacíos), por eso el orden respecto de
    /// <c>MigrateAsync</c> (que ya corrió en la base) no importa.
    /// </summary>
    public new async Task InitializeAsync()
    {
        await base.InitializeAsync();

        var sqlPath = Path.Combine(AppContext.BaseDirectory, "Esquema", "legado-004.sql");
        if (!File.Exists(sqlPath))
            sqlPath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../Esquema/legado-004.sql"));

        var sql = await File.ReadAllTextAsync(sqlPath);
        var batches = Regex.Split(sql, @"^\s*GO\s*$", RegexOptions.Multiline | RegexOptions.IgnoreCase);

        await using var conn = new SqlConnection(ConnectionString);
        await conn.OpenAsync();

        // mix3-minimo.sql ya crea una Inv_Existencias simplificada (sin trigger ni columnas extra) y vacía; el script 004
        // trae la definición completa de MIX3, así que se reemplaza.
        await using (var drop = conn.CreateCommand())
        {
            drop.CommandText = "IF OBJECT_ID('dbo.Inv_Existencias', 'U') IS NOT NULL DROP TABLE dbo.Inv_Existencias;";
            await drop.ExecuteNonQueryAsync();
        }

        foreach (var batch in batches)
        {
            var trimmed = batch.Trim();
            if (string.IsNullOrWhiteSpace(trimmed)) continue;
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = trimmed;
            await cmd.ExecuteNonQueryAsync();
        }

        var sqlPath005 = Path.Combine(AppContext.BaseDirectory, "Esquema", "legado-005.sql");
        if (!File.Exists(sqlPath005))
            sqlPath005 = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../Esquema/legado-005.sql"));

        if (File.Exists(sqlPath005))
        {
            var sql005 = await File.ReadAllTextAsync(sqlPath005);
            var batches005 = Regex.Split(sql005, @"^\s*GO\s*$", RegexOptions.Multiline | RegexOptions.IgnoreCase);
            foreach (var batch in batches005)
            {
                var trimmed = batch.Trim();
                if (string.IsNullOrWhiteSpace(trimmed)) continue;
                await using var cmd = conn.CreateCommand();
                cmd.CommandText = trimmed;
                await cmd.ExecuteNonQueryAsync();
            }
        }
    }
}

[CollectionDefinition("Aplicar")]
public sealed class AplicarCollection : ICollectionFixture<BaseDatos004Fixture>;

[CollectionDefinition("Eliminar")]
public sealed class EliminarCollection : ICollectionFixture<BaseDatos004Fixture>;
