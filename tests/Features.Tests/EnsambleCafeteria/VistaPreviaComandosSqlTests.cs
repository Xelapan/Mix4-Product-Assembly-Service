using System.Diagnostics;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Features.Tests.Infraestructura;
using Microsoft.Data.SqlClient;
using Shouldly;
using Xunit;
using Xunit.Abstractions;
using static Features.Tests.Infraestructura.Datos1053;

namespace Features.Tests.EnsambleCafeteria;

/// <summary>
/// Costo en comandos SQL de la vista previa del 1053 con el renglón 3 en captura, con el adaptador real de fórmulas.
/// Antes: un conteo, el SP y una lectura de precios por cada artículo (41 comandos de fórmulas). Ahora: un conteo y una
/// lectura de precios por cálculo y el SP una vez por (artículo, cantidad): 15 comandos de fórmulas.
/// </summary>
public class VistaPreviaComandosSqlTests : IClassFixture<BaseDatosFormulacionesFixture>
{
    private const int Repeticiones = 5;

    private readonly BaseDatosFormulacionesFixture _fixture;
    private readonly ApiFactoryVistaPreviaSql _factory;
    private readonly ITestOutputHelper _salida;

    public VistaPreviaComandosSqlTests(BaseDatosFormulacionesFixture fixture, ITestOutputHelper salida)
    {
        _fixture = fixture;
        _salida = salida;
        _factory = new ApiFactoryVistaPreviaSql(fixture);
    }

    private static readonly (string Tipo, int Articulo)[] OpcionesR1 =
        [(TipoEmbutido, JamonPavo), (TipoFrijol, FrijolVolteado), (TipoPan14, Champurrada), (TipoBebidaCaliente, CafeTermo)];

    private static readonly (string Tipo, int Articulo)[] OpcionesR2 =
        [(TipoEmbutido, Chorizo), (TipoFrijol, FrijolParado), (TipoPlatano, PlatanoFrito), (TipoHuevo, HuevosRevueltos),
         (TipoBebidaCaliente, CafeTermo)];

    private static readonly (string Tipo, int Articulo)[] OpcionesR3 =
        [(TipoGuarnicion1, Arroz), (TipoGuarnicion2, Macedonia), (TipoBebida, Limonada), (TipoPan16, PanSinMantequilla)];

    private async Task<int> SembrarAsync()
    {
        await using var conn = new SqlConnection(_fixture.ConnectionString);
        await conn.OpenAsync();

        var idEnsamblePos = await ScalarAsync(conn,
            "INSERT INTO dbo.Pro_EnsambleCaf (IdBodega, Fecha, IdUsuario, Estado) OUTPUT INSERTED.IdDocumento " +
            "VALUES (@bodega, GETDATE(), @usuario, 0)",
            ("@bodega", 59), ("@usuario", TokenPruebas.UsuarioAId));

        await SembrarRenglonAsync(conn, idEnsamblePos, Tipico, 3m, OpcionesR1);
        await SembrarRenglonAsync(conn, idEnsamblePos, LosAltos, 2m, OpcionesR2);
        return idEnsamblePos;
    }

    private static async Task SembrarRenglonAsync(
        SqlConnection conn, int idEnsamblePos, int idPlatillo, decimal cantidad, (string Tipo, int Articulo)[] opciones)
    {
        var firma = $"{idPlatillo}|{string.Join(",", opciones.OrderBy(o => o.Tipo, StringComparer.Ordinal).Select(o => o.Articulo))}";
        var idRenglon = await ScalarAsync(conn,
            "INSERT INTO dbo.Pro_EnsambleCafDetalle (IdDocumento, IdPlatillo, Cantidad, Firma) OUTPUT INSERTED.IdRenglon " +
            "VALUES (@doc, @platillo, @cantidad, @firma)",
            ("@doc", idEnsamblePos), ("@platillo", idPlatillo), ("@cantidad", cantidad), ("@firma", firma));

        foreach (var (tipo, articulo) in opciones)
        {
            await ScalarAsync(conn,
                "INSERT INTO dbo.Pro_EnsambleCafDetalleOpcion (IdRenglon, IdOpcionTipo, IdArticulo) OUTPUT INSERTED.IdRenglon " +
                "VALUES (@renglon, @tipo, @articulo)",
                ("@renglon", idRenglon), ("@tipo", tipo), ("@articulo", articulo));
        }
    }

    private static async Task<int> ScalarAsync(SqlConnection conn, string sql, params (string Nombre, object Valor)[] parametros)
    {
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        foreach (var (nombre, valor) in parametros)
            cmd.Parameters.AddWithValue(nombre, valor);
        return (int)(await cmd.ExecuteScalarAsync())!;
    }

    private static object RenglonR3() => new
    {
        idPlatillo = CordonBleu,
        cantidad = 2m,
        opciones = OpcionesR3.Select(o => new { idOpcionTipo = o.Tipo, idArticulo = o.Articulo }).ToArray()
    };

    private static bool EsDeFormulas(string c) =>
        c.Contains("[Pro_Formulacion]") || c.Contains("Pro_ObtenerFormulacion") || c.Contains("[Precio]");

    [Fact]
    public async Task VistaPrevia_1053ConR3_UsaMenosComandosSqlYLasCifrasNoCambian()
    {
        var idDoc = await SembrarAsync();
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TokenPruebas.GenerarTokenUsuarioA());
        var ruta = $"/api/ensambles/pos/{idDoc}/vista-previa";

        // Calentamiento: JIT, planes de consulta y conexiones.
        (await client.PostAsJsonAsync(ruta, new { renglon = RenglonR3() })).StatusCode.ShouldBe(HttpStatusCode.OK);

        var tiempos = new List<double>();
        JsonElement cuerpo = default;
        for (var i = 0; i < Repeticiones; i++)
        {
            _factory.Sql.Limpiar();
            var reloj = Stopwatch.StartNew();
            var res = await client.PostAsJsonAsync(ruta, new { renglon = RenglonR3() });
            reloj.Stop();
            res.StatusCode.ShouldBe(HttpStatusCode.OK);
            cuerpo = await res.Content.ReadFromJsonAsync<JsonElement>();
            tiempos.Add(reloj.Elapsed.TotalMilliseconds);
        }

        var comandos = _factory.Sql.Comandos;
        var deFormulas = comandos.Count(EsDeFormulas);
        tiempos.Sort();
        _salida.WriteLine(
            $"Vista previa 1053 + R3: {comandos.Count} comandos SQL ({deFormulas} de fórmulas); " +
            $"mediana {tiempos[Repeticiones / 2]:F1} ms (mín {tiempos[0]:F1}, máx {tiempos[^1]:F1}) en {Repeticiones} corridas.");
        _salida.WriteLine(string.Join("\n---\n", comandos));

        // Las cifras no cambian con la optimización.
        cuerpo.GetProperty("montoEnsamblePos").GetDecimal().ShouldBe(56.39063m);
        cuerpo.GetProperty("montoRenglon").GetDecimal().ShouldBe(30.81338m);
        cuerpo.GetProperty("montoTotal").GetDecimal().ShouldBe(87.20401m);
        cuerpo.GetProperty("sumaPorItem").GetDecimal().ShouldBe(87.20402m);
        cuerpo.GetProperty("numeroLineas").GetInt32().ShouldBe(23);
        cuerpo.GetProperty("faltantes").EnumerateArray().ShouldHaveSingleItem()
            .GetProperty("falta").GetDecimal().ShouldBe(3.62525m);

        // 15 pares (artículo, cantidad): un conteo, 13 SP (dos artículos no tienen fórmula) y una lectura de precios.
        deFormulas.ShouldBe(15, string.Join("\n---\n", comandos));

        // Antes de agrupar la lectura de fórmulas eran 47 comandos; la cota deja margen sin permitir volver a ese orden.
        comandos.Count.ShouldBeLessThanOrEqualTo(23, string.Join("\n---\n", comandos));
    }
}
