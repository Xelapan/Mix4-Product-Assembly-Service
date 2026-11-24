using System.Diagnostics;
using System.Net;
using Features.Tests.Infraestructura;
using Microsoft.Data.SqlClient;
using Shouldly;
using Xunit;
using Xunit.Abstractions;

namespace Features.Tests.EnsambleCafeteria.Consultas;

/// <summary>
/// Prueba manual de rendimiento: un mes de ensambles de una bodega en el contenedor y una página del listado
/// menos de 2 segundos. Se ejecuta a mano: <c>dotnet test --filter "Category=Manual&amp;FullyQualifiedName~Rendimiento"</c>.
/// Siembra por SQL por conjuntos 3 000 ensambles de Cafeteria Esperanza en septiembre de 2026 (mitad aplicados con su
/// ingreso, 5 renglones cada uno); no toca los datos del 26/10/2026 de las demás pruebas.
/// </summary>
[Collection("Consultas")]
[Trait("Category", "Manual")]
public class ListarEnsamblesPosRendimientoTests(ConsultasFixture fixture, ITestOutputHelper salida)
{
    private const int EnsamblesPos = 3000;
    private const string Mes = "fechaInicio=2026-09-01&fechaFin=2026-09-30";

    private async Task SembrarMesAsync()
    {
        const string sql = """
            DECLARE @n TABLE (i int PRIMARY KEY);
            INSERT INTO @n
            SELECT TOP (@docs) ROW_NUMBER() OVER (ORDER BY (SELECT NULL))
            FROM sys.all_objects a CROSS JOIN sys.all_objects b;

            INSERT INTO dbo.Pro_EnsambleCaf (IdBodega, IdDestino, Fecha, IdUsuario, Estado, IdMotivo, Observaciones, FechaAplicado)
            SELECT 59, CASE WHEN i % 2 = 0 THEN 70373 END, DATEADD(minute, i * 14, '2026-09-01'),
                   'a1111111-1111-1111-1111-111111111111', CASE WHEN i % 2 = 0 THEN 1 ELSE 0 END, 43,
                   'perf-' + CAST(i AS varchar(10)), CASE WHEN i % 2 = 0 THEN DATEADD(minute, i * 14, '2026-09-01') END
            FROM @n;

            INSERT INTO dbo.Pro_EnsambleCafDetalle (IdDocumento, IdPlatillo, Cantidad, Firma)
            SELECT d.IdDocumento, 15709 + (r.i % 2), 1, CAST(15709 + (r.i % 2) AS varchar(10)) + '|' + CAST(r.i AS varchar(10))
            FROM dbo.Pro_EnsambleCaf d
            CROSS JOIN (VALUES (1), (2), (3), (4), (5)) AS r(i)
            WHERE d.Observaciones LIKE 'perf-%';

            INSERT INTO dbo.Inv_Movimiento (Fecha, TotalCosto, TotalPrecio, IdBodega, IdEntidad, IdTipoMov, Estado, Observaciones, IdUsuario)
            SELECT CAST(d.Fecha AS date), 10 + (d.IdDocumento % 100), 0, 59, 59, 22, 1, d.Observaciones,
                   'a1111111-1111-1111-1111-111111111111'
            FROM dbo.Pro_EnsambleCaf d
            WHERE d.Observaciones LIKE 'perf-%' AND d.Estado = 1;

            UPDATE d SET IdIngreso = m.IdMovInventario
            FROM dbo.Pro_EnsambleCaf d
            INNER JOIN dbo.Inv_Movimiento m ON CAST(m.Observaciones AS varchar(100)) = d.Observaciones
            WHERE d.Observaciones LIKE 'perf-%' AND d.Estado = 1;
            """;

        await using var conn = new SqlConnection(fixture.ConnectionString);
        await conn.OpenAsync();
        await using var cmd = new SqlCommand(sql, conn) { CommandTimeout = 300 };
        cmd.Parameters.AddWithValue("@docs", EnsamblesPos);
        await cmd.ExecuteNonQueryAsync();
    }

    private async Task<(TimeSpan Tiempo, int Total)> MedirAsync(HttpClient client, string consulta)
    {
        var reloj = Stopwatch.StartNew();
        var respuesta = await client.GetAsync($"/api/ensambles/pos?{consulta}");
        reloj.Stop();
        respuesta.StatusCode.ShouldBe(HttpStatusCode.OK, await respuesta.Content.ReadAsStringAsync());
        var pagina = await respuesta.JsonAsync();
        return (reloj.Elapsed, pagina.GetProperty("total").GetInt32());
    }

    [Fact]
    public async Task Una_pagina_de_un_mes_de_ensambles_de_una_bodega_tarda_menos_de_2_segundos()
    {
        await SembrarMesAsync();
        using var client = fixture.Cliente(TokenPruebas.GenerarTokenUsuarioA());

        // Calentamiento (JIT, plan de consulta, conexión).
        await MedirAsync(client, $"{Mes}&tamano=20");

        var (tiempo, total) = await MedirAsync(client, $"{Mes}&tamano=20&pagina=1");
        salida.WriteLine($"Pagina 1 (tamano 20) de {total} ensambles del mes: {tiempo.TotalMilliseconds:F0} ms");
        total.ShouldBe(EnsamblesPos);
        tiempo.ShouldBeLessThan(TimeSpan.FromSeconds(2));

        var (tiempoFiltrado, totalFiltrado) = await MedirAsync(client,
            $"{Mes}&tamano=20&estado=Aplicado&idDestino=70373&costoMin=20&costoMax=60&renglonesMin=5");
        salida.WriteLine($"Pagina con filtros (estado, destino, costo, renglones): {totalFiltrado} filas, {tiempoFiltrado.TotalMilliseconds:F0} ms");
        tiempoFiltrado.ShouldBeLessThan(TimeSpan.FromSeconds(2));

        var (tiempoUltima, _) = await MedirAsync(client, $"{Mes}&tamano=20&pagina=150");
        salida.WriteLine($"Ultima pagina (150): {tiempoUltima.TotalMilliseconds:F0} ms");
        tiempoUltima.ShouldBeLessThan(TimeSpan.FromSeconds(2));
    }
}
