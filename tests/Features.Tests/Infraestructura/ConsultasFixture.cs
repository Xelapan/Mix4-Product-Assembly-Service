using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;
using Xunit;

namespace Features.Tests.Infraestructura;

/// <summary>
/// Fixture de la colección xUnit <c>"Consultas"</c>: un contenedor propio con el esquema de la 004
/// (<see cref="BaseDatos004Fixture"/>) más el script de esquema 005 (<c>aspnet_Users</c> mínima). Una sola vez
/// ejecuta <see cref="SiembraConsultas"/>, en este orden: contenedor y esquemas, <see cref="ApiFactoryConsultas"/> sobre
/// este mismo fixture, 1052 sembrado y aplicado, y el resto de los ensambles por SQL. Solo Testcontainers.
/// </summary>
public sealed class ConsultasFixture : BaseDatos004Fixture, IAsyncLifetime
{
    /// <summary>Ids de los ensambles y movimientos sembrados (disponible después de <see cref="InitializeAsync"/>).</summary>
    public EscenarioConsultas Escenario { get; private set; } = null!;

    public new async Task InitializeAsync()
    {
        await base.InitializeAsync();

        await CargarEsquema005Async();

        // La fábrica se conserva para que las
        // pruebas de la colección la compartan.
        Factory = new ApiFactoryConsultas(this);
        Escenario = await SiembraConsultas.SembrarAsync(this, Factory);
    }

    public new async Task DisposeAsync()
    {
        Factory?.Dispose();
        await base.DisposeAsync();
    }

    /// <summary>Fábrica de la API con reloj fijo, compartida por las pruebas de la colección.</summary>
    internal ApiFactoryConsultas Factory { get; private set; } = null!;

    private async Task CargarEsquema005Async()
    {
        var sqlPath = Path.Combine(AppContext.BaseDirectory, "Esquema", "legado-005.sql");
        if (!File.Exists(sqlPath))
            sqlPath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../Esquema/legado-005.sql"));

        var sql = await File.ReadAllTextAsync(sqlPath);
        var batches = Regex.Split(sql, @"^\s*GO\s*$", RegexOptions.Multiline | RegexOptions.IgnoreCase);

        await using var conn = new SqlConnection(ConnectionString);
        await conn.OpenAsync();
        foreach (var batch in batches)
        {
            var trimmed = batch.Trim();
            if (string.IsNullOrWhiteSpace(trimmed)) continue;
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = trimmed;
            await cmd.ExecuteNonQueryAsync();
        }
    }
}

[CollectionDefinition("Consultas")]
public sealed class ConsultasCollection : ICollectionFixture<ConsultasFixture>;
