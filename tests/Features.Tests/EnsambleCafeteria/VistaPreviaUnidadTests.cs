using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Features.Tests.Infraestructura;
using Microsoft.Data.SqlClient;
using Shouldly;
using Xunit;
using static Features.Tests.Infraestructura.Datos1053;

namespace Features.Tests.EnsambleCafeteria;

/// <summary>
/// Pruebas de unidad de medida en vista previa.
/// </summary>
public class VistaPreviaUnidadTests : IClassFixture<BaseDatosFixture>
{
    private readonly BaseDatosFixture _fixture;
    private readonly ApiFactoryVistaPrevia _factory;

    public VistaPreviaUnidadTests(BaseDatosFixture fixture)
    {
        _fixture = fixture;
        _factory = new ApiFactoryVistaPrevia(fixture);
    }

    private HttpClient CrearClienteAutenticado(string token)
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    private static string Ruta(int idEnsamblePos) => $"/api/ensambles/pos/{idEnsamblePos}/vista-previa";

    private static readonly (string Tipo, int Articulo)[] OpcionesR1 =
        [(TipoEmbutido, JamonPavo), (TipoFrijol, FrijolVolteado), (TipoPan14, Champurrada), (TipoBebidaCaliente, CafeTermo)];

    private static readonly (string Tipo, int Articulo)[] OpcionesR2 =
        [(TipoEmbutido, Chorizo), (TipoFrijol, FrijolParado), (TipoPlatano, PlatanoFrito), (TipoHuevo, HuevosRevueltos),
         (TipoBebidaCaliente, CafeTermo)];

    private static readonly (string Tipo, int Articulo)[] OpcionesR3 =
        [(TipoGuarnicion1, Arroz), (TipoGuarnicion2, Macedonia), (TipoBebida, Limonada), (TipoPan16, PanSinMantequilla)];

    private static object RenglonR3() => new
    {
        idPlatillo = CordonBleu,
        cantidad = 2m,
        opciones = OpcionesR3.Select(o => new { idOpcionTipo = o.Tipo, idArticulo = o.Articulo }).ToArray()
    };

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

    [Fact]
    public async Task VistaPrevia_1053ConR3_AcumuladoEInsumosTraenUnidadesDelEnsamble_YCifrasNoCambian()
    {
        var idDoc = await SembrarAsync();
        var client = CrearClienteAutenticado(TokenPruebas.GenerarTokenUsuarioA());

        var res = await client.PostAsJsonAsync(Ruta(idDoc), new { renglon = RenglonR3() });
        res.StatusCode.ShouldBe(HttpStatusCode.OK);

        var body = await res.Content.ReadFromJsonAsync<JsonElement>();

        body.GetProperty("montoTotal").GetDecimal().ShouldBe(87.20401m);
        body.GetProperty("sumaPorItem").GetDecimal().ShouldBe(87.20402m);

        var acumulado = body.GetProperty("acumulado").EnumerateArray().ToList();
        acumulado.Count.ShouldBe(23);

        var aceite = acumulado.Single(f => f.GetProperty("idArticulo").GetInt32() == Aceite);
        aceite.GetProperty("unidad").GetString().ShouldBe("galón");

        var crema = acumulado.Single(f => f.GetProperty("idArticulo").GetInt32() == Crema);
        crema.GetProperty("unidad").GetString().ShouldBe("litro");

        var cordonBlue = acumulado.Single(f => f.GetProperty("idArticulo").GetInt32() == PrCordonBlue);
        cordonBlue.GetProperty("unidad").GetString().ShouldBe("unidad");

        var chorizo = acumulado.Single(f => f.GetProperty("idArticulo").GetInt32() == ChorizoAlemana);
        chorizo.GetProperty("unidad").GetString().ShouldBe("libra");

        // Sandía normal y sandía (Gasto) traen la misma unidad
        var sandias = acumulado.Where(f => f.GetProperty("idArticulo").GetInt32() == Sandia).ToList();
        sandias.Count.ShouldBe(2);
        sandias[0].GetProperty("unidad").GetString().ShouldBe("unidad");
        sandias[1].GetProperty("unidad").GetString().ShouldBe("unidad");

        // Materia prima sin tipo 1 (80414 - cilantro) trae unidad vacía
        var cilantro = acumulado.Single(f => f.GetProperty("idArticulo").GetInt32() == Cilantro);
        cilantro.GetProperty("unidad").GetString().ShouldBe(string.Empty);

        foreach (var fila in acumulado)
        {
            fila.TryGetProperty("unidad", out _).ShouldBeTrue();
        }

        var porItem = body.GetProperty("porItem").EnumerateArray().ToList();
        var insumosTotales = porItem.SelectMany(i => i.GetProperty("insumos").EnumerateArray()).ToList();
        insumosTotales.Count.ShouldBeGreaterThan(0);

        foreach (var insumo in insumosTotales)
        {
            var idArticulo = insumo.GetProperty("idArticulo").GetInt32();
            var unidad = insumo.GetProperty("unidad").GetString();
            if (idArticulo == Cilantro)
                unidad.ShouldBe(string.Empty);
            else if (idArticulo == Aceite)
                unidad.ShouldBe("galón");
            else if (idArticulo == Crema)
                unidad.ShouldBe("litro");
            else if (idArticulo == PrCordonBlue || idArticulo == PanQ050 || idArticulo == Sandia || idArticulo == Platano || idArticulo == Huevo || idArticulo == Chuchito)
                unidad.ShouldBe("unidad");
            else
                unidad.ShouldBe("libra");
        }
    }

    [Fact]
    public async Task VistaPrevia_1053ConR3_ElFaltanteTraeLaUnidadDelArticulo()
    {
        var idDoc = await SembrarAsync();
        var client = CrearClienteAutenticado(TokenPruebas.GenerarTokenUsuarioA());

        var res = await client.PostAsJsonAsync(Ruta(idDoc), new { renglon = RenglonR3() });
        res.StatusCode.ShouldBe(HttpStatusCode.OK);

        var body = await res.Content.ReadFromJsonAsync<JsonElement>();
        var faltante = body.GetProperty("faltantes").EnumerateArray().ShouldHaveSingleItem();
        faltante.GetProperty("idArticulo").GetInt32().ShouldBe(FrijolColorado);
        faltante.GetProperty("unidad").GetString().ShouldBe("libra");
    }
}
