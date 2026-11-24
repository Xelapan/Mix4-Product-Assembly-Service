using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using mix4_product_assembly_service.Infrastructure.Persistence;
using Testcontainers.MsSql;
using Xunit;

namespace Features.Tests.Infraestructura;

public class BaseDatosFixture : IAsyncLifetime
{
    private readonly MsSqlContainer _container = new MsSqlBuilder("mcr.microsoft.com/mssql/server:2022-latest")
        .Build();

    public string ConnectionString => _container.GetConnectionString();

    public async Task InitializeAsync()
    {
        await _container.StartAsync();

        await using (var conn = new SqlConnection(ConnectionString))
        {
            await conn.OpenAsync();
            await EjecutarScriptAsync(conn, "mix3-minimo.sql");
            await EjecutarScriptAsync(conn, "legado-007.sql");
        }

        var options = new DbContextOptionsBuilder<EnsambleCafDbContext>()
            .UseSqlServer(ConnectionString, o =>
            {
                o.UseCompatibilityLevel(130);
                o.MigrationsHistoryTable("__EFMigrationsHistory_EnsambleCaf");
            })
            .Options;

        await using var db = new EnsambleCafDbContext(options);
        await db.Database.MigrateAsync();
    }

    private static async Task EjecutarScriptAsync(SqlConnection conn, string nombreScript)
    {
        var sqlPath = Path.Combine(AppContext.BaseDirectory, "Esquema", nombreScript);
        if (!File.Exists(sqlPath))
        {
            sqlPath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, $"../../../Esquema/{nombreScript}"));
        }

        var sql = await File.ReadAllTextAsync(sqlPath);
        var batches = Regex.Split(sql, @"^\s*GO\s*$", RegexOptions.Multiline | RegexOptions.IgnoreCase);

        foreach (var batch in batches)
        {
            var trimmed = batch.Trim();
            if (string.IsNullOrWhiteSpace(trimmed)) continue;
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = trimmed;
            await cmd.ExecuteNonQueryAsync();
        }
    }

    public Task DisposeAsync() => _container.DisposeAsync().AsTask();
}
