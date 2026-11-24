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
/// <c>POST /api/ensambles/pos/{id}/vista-previa</c> con el ensamble 1053 (Cafeteria Esperanza, bodega 59):
/// Renglón 1 Tipico × 3 y Renglón 2 Los altos × 2 guardados. Ensamble, renglones y seguridad van a la
/// base real del contenedor; las fórmulas, el catálogo, las existencias y las opciones, a los dobles del 1053.
/// </summary>
public class VistaPreviaTests : IClassFixture<BaseDatosFixture>
{
    private readonly BaseDatosFixture _fixture;
    private readonly ApiFactoryVistaPrevia _factory;

    public VistaPreviaTests(BaseDatosFixture fixture)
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

    /// <summary>Renglón 3 Cordon Bleu × 2 tal como lo envía la pantalla.</summary>
    private static object RenglonR3(decimal cantidad = 2m) => new
    {
        idPlatillo = CordonBleu,
        cantidad,
        opciones = OpcionesR3.Select(o => new { idOpcionTipo = o.Tipo, idArticulo = o.Articulo }).ToArray()
    };

    private sealed record EnsamblePosSembrado(int IdEnsamblePos, int IdR1, int IdR2, int? IdR3);

    /// <summary>Siembra por SQL un borrador con Renglón 1 y Renglón 2, sin pasar por la API.</summary>
    private async Task<EnsamblePosSembrado> SembrarAsync(int idBodega = 59, string idUsuario = TokenPruebas.UsuarioAId, bool conR3 = false)
    {
        await using var conn = new SqlConnection(_fixture.ConnectionString);
        await conn.OpenAsync();

        var idEnsamblePos = await ScalarAsync(conn,
            "INSERT INTO dbo.Pro_EnsambleCaf (IdBodega, Fecha, IdUsuario, Estado) OUTPUT INSERTED.IdDocumento " +
            "VALUES (@bodega, GETDATE(), @usuario, 0)",
            ("@bodega", idBodega), ("@usuario", idUsuario));

        var r1 = await SembrarRenglonAsync(conn, idEnsamblePos, Tipico, 3m, OpcionesR1);
        var r2 = await SembrarRenglonAsync(conn, idEnsamblePos, LosAltos, 2m, OpcionesR2);
        int? r3 = conR3 ? await SembrarRenglonAsync(conn, idEnsamblePos, CordonBleu, 2m, OpcionesR3) : null;

        return new EnsamblePosSembrado(idEnsamblePos, r1, r2, r3);
    }

    private static async Task<int> SembrarRenglonAsync(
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

        return idRenglon;
    }

    private static async Task<int> ScalarAsync(SqlConnection conn, string sql, params (string Nombre, object Valor)[] parametros)
    {
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        foreach (var (nombre, valor) in parametros)
            cmd.Parameters.AddWithValue(nombre, valor);
        return (int)(await cmd.ExecuteScalarAsync())!;
    }

    private static async Task<JsonElement> LeerAsync(HttpResponseMessage res) =>
        await res.Content.ReadFromJsonAsync<JsonElement>();

    private static decimal Monto(JsonElement body, string propiedad) => body.GetProperty(propiedad).GetDecimal();

    [Fact]
    public async Task VistaPrevia_RenglonR3EnCaptura_Devuelve200ConLasCifrasDelEnsamble()
    {
        var doc = await SembrarAsync();
        var client = CrearClienteAutenticado(TokenPruebas.GenerarTokenUsuarioA());

        var res = await client.PostAsJsonAsync(Ruta(doc.IdEnsamblePos), new { renglon = RenglonR3() });

        res.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await LeerAsync(res);
        Monto(body, "montoEnsamblePos").ShouldBe(56.39063m);
        Monto(body, "montoRenglon").ShouldBe(30.81338m);
        Monto(body, "montoTotal").ShouldBe(87.20401m);
        Monto(body, "sumaPorItem").ShouldBe(87.20402m);
        body.GetProperty("numeroLineas").GetInt32().ShouldBe(23);

        var faltante = body.GetProperty("faltantes").EnumerateArray().ShouldHaveSingleItem();
        faltante.GetProperty("idArticulo").GetInt32().ShouldBe(FrijolColorado);
        faltante.GetProperty("falta").GetDecimal().ShouldBe(3.62525m);
    }

    [Fact]
    public async Task VistaPrevia_SinRenglonEnCaptura_MontoRenglonCeroYTotalesDelEnsamble()
    {
        var doc = await SembrarAsync();
        var client = CrearClienteAutenticado(TokenPruebas.GenerarTokenUsuarioA());

        var res = await client.PostAsJsonAsync(Ruta(doc.IdEnsamblePos), new { });

        res.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await LeerAsync(res);
        Monto(body, "montoRenglon").ShouldBe(0.00000m);
        Monto(body, "montoEnsamblePos").ShouldBe(56.39063m);
        Monto(body, "montoTotal").ShouldBe(56.39063m);
    }

    [Fact]
    public async Task VistaPrevia_CantidadCero_Devuelve400()
    {
        var doc = await SembrarAsync();
        var client = CrearClienteAutenticado(TokenPruebas.GenerarTokenUsuarioA());

        var res = await client.PostAsJsonAsync(Ruta(doc.IdEnsamblePos), new { renglon = RenglonR3(cantidad: 0m) });

        res.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task VistaPrevia_RenglonEditadoSinRenglon_Devuelve400()
    {
        var doc = await SembrarAsync(conR3: true);
        var client = CrearClienteAutenticado(TokenPruebas.GenerarTokenUsuarioA());

        var res = await client.PostAsJsonAsync(Ruta(doc.IdEnsamblePos), new { idRenglonEditado = doc.IdR3 });

        res.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task VistaPrevia_DosOpcionesEnElMismoTipo_Devuelve422()
    {
        var doc = await SembrarAsync();
        var client = CrearClienteAutenticado(TokenPruebas.GenerarTokenUsuarioA());

        var res = await client.PostAsJsonAsync(Ruta(doc.IdEnsamblePos), new
        {
            renglon = new
            {
                idPlatillo = CordonBleu,
                cantidad = 2m,
                opciones = new[]
                {
                    new { idOpcionTipo = TipoGuarnicion1, idArticulo = Arroz },
                    new { idOpcionTipo = TipoGuarnicion1, idArticulo = Macedonia }
                }
            }
        });

        res.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
    }

    [Fact]
    public async Task VistaPrevia_DevuelveTodasLasFilasYElFiltroDeLaPantallaDejaSoloLosFaltantes()
    {
        var doc = await SembrarAsync();
        var client = CrearClienteAutenticado(TokenPruebas.GenerarTokenUsuarioA());

        var res = await client.PostAsJsonAsync(Ruta(doc.IdEnsamblePos), new { renglon = RenglonR3() });

        res.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await LeerAsync(res);
        var acumulado = body.GetProperty("acumulado").EnumerateArray().ToList();
        var porItem = body.GetProperty("porItem").EnumerateArray().ToList();
        acumulado.Count.ShouldBe(23);
        porItem.Count.ShouldBe(15);

        var soloFaltantes = acumulado.Where(f => f.GetProperty("estado").GetString() == "faltante").ToList();
        soloFaltantes.ShouldHaveSingleItem().GetProperty("idArticulo").GetInt32().ShouldBe(FrijolColorado);
        acumulado.Where(f => f.GetProperty("estado").GetString() == "ok").Count().ShouldBe(22);

        var itemsConFaltante = porItem.Where(i => i.GetProperty("tieneFaltante").GetBoolean()).ToList();
        itemsConFaltante.ShouldHaveSingleItem().GetProperty("idArticulo").GetInt32().ShouldBe(FrijolParado);

        // Filtrar en la pantalla no cambia los totales.
        Monto(body, "montoTotal").ShouldBe(87.20401m);
        Monto(body, "montoRenglon").ShouldBe(30.81338m);
        body.GetProperty("esAplicable").GetBoolean().ShouldBeFalse();
        body.GetProperty("motivos").EnumerateArray().Select(m => m.GetString())
            .ShouldContain("faltan 3.62525 frijol colorado");
    }

    [Fact]
    public async Task VistaPrevia_EnsambleInexistente_Devuelve404()
    {
        var client = CrearClienteAutenticado(TokenPruebas.GenerarTokenUsuarioA());

        var res = await client.PostAsJsonAsync(Ruta(987654), new { renglon = RenglonR3() });

        res.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task VistaPrevia_UsuarioBSobreEnsambleDeLaBodega59_Devuelve404()
    {
        var doc = await SembrarAsync(idBodega: 59);
        var clientB = CrearClienteAutenticado(TokenPruebas.GenerarTokenUsuarioB());

        var res = await clientB.PostAsJsonAsync(Ruta(doc.IdEnsamblePos), new { renglon = RenglonR3() });

        res.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task VistaPrevia_SinToken_Devuelve401()
    {
        var doc = await SembrarAsync();
        var anonimo = _factory.CreateClient();

        var res = await anonimo.PostAsJsonAsync(Ruta(doc.IdEnsamblePos), new { renglon = RenglonR3() });

        res.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task VistaPrevia_EnsamblePosAplicado_Devuelve422()
    {
        var doc = await SembrarAsync();
        await using (var conn = new SqlConnection(_fixture.ConnectionString))
        {
            await conn.OpenAsync();
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = "UPDATE dbo.Pro_EnsambleCaf SET Estado = 1 WHERE IdDocumento = @id";
            cmd.Parameters.AddWithValue("@id", doc.IdEnsamblePos);
            await cmd.ExecuteNonQueryAsync();
        }
        var client = CrearClienteAutenticado(TokenPruebas.GenerarTokenUsuarioA());

        var res = await client.PostAsJsonAsync(Ruta(doc.IdEnsamblePos), new { renglon = RenglonR3() });

        res.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        var problema = await LeerAsync(res);
        problema.GetProperty("detail").GetString().ShouldBe("La vista previa solo está disponible para ensambles sin aplicar.");
    }

    private static readonly string[] TablasDelEnsamblePos =
        ["Pro_EnsambleCaf", "Pro_EnsambleCafDetalle", "Pro_EnsambleCafDetalleOpcion"];

    /// <summary>Conteo y suma de verificación de cada tabla <c>Pro_EnsambleCaf*</c>.</summary>
    private async Task<Dictionary<string, (int Filas, int? Checksum)>> HuellaTablasAsync()
    {
        var huella = new Dictionary<string, (int, int?)>();
        await using var conn = new SqlConnection(_fixture.ConnectionString);
        await conn.OpenAsync();
        foreach (var tabla in TablasDelEnsamblePos)
        {
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = $"SELECT COUNT(*), CHECKSUM_AGG(BINARY_CHECKSUM(*)) FROM dbo.{tabla}";
            await using var reader = await cmd.ExecuteReaderAsync();
            await reader.ReadAsync();
            huella[tabla] = (reader.GetInt32(0), reader.IsDBNull(1) ? null : reader.GetInt32(1));
        }
        return huella;
    }

    [Fact]
    public async Task VistaPrevia_ConSinRenglonYEditando_NoEscribeEnLasTablasDelEnsamblePos()
    {
        var doc = await SembrarAsync(conR3: true);
        var client = CrearClienteAutenticado(TokenPruebas.GenerarTokenUsuarioA());

        var antes = await HuellaTablasAsync();
        antes["Pro_EnsambleCaf"].Filas.ShouldBeGreaterThan(0);
        antes["Pro_EnsambleCafDetalle"].Filas.ShouldBeGreaterThan(0);
        antes["Pro_EnsambleCafDetalleOpcion"].Filas.ShouldBeGreaterThan(0);

        var solicitudes = new object[]
        {
            new { renglon = RenglonR3() },                                        // con renglón en captura
            new { },                                                              // sin renglón
            new { renglon = RenglonR3(), idRenglonEditado = doc.IdR3 },           // editando un renglón guardado
        };

        foreach (var solicitud in solicitudes)
        {
            var res = await client.PostAsJsonAsync(Ruta(doc.IdEnsamblePos), solicitud);
            res.StatusCode.ShouldBe(HttpStatusCode.OK);

            var despues = await HuellaTablasAsync();
            foreach (var tabla in TablasDelEnsamblePos)
                despues[tabla].ShouldBe(antes[tabla], $"la vista previa no debe escribir en {tabla}");
        }
    }

    [Fact]
    public async Task VistaPrevia_EditandoR3Guardado_ExcluyeElRenglonDelEnsamblePos()
    {
        var doc = await SembrarAsync(conR3: true);
        var client = CrearClienteAutenticado(TokenPruebas.GenerarTokenUsuarioA());

        var res = await client.PostAsJsonAsync(Ruta(doc.IdEnsamblePos),
            new { renglon = RenglonR3(), idRenglonEditado = doc.IdR3 });

        res.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await LeerAsync(res);
        Monto(body, "montoEnsamblePos").ShouldBe(56.39063m);
        Monto(body, "montoRenglon").ShouldBe(30.81338m);
        Monto(body, "montoTotal").ShouldBe(87.20401m);
    }

    [Fact]
    public async Task VistaPrevia_RenglonEditadoInexistente_Devuelve422()
    {
        var doc = await SembrarAsync(conR3: true);
        var client = CrearClienteAutenticado(TokenPruebas.GenerarTokenUsuarioA());

        var res = await client.PostAsJsonAsync(Ruta(doc.IdEnsamblePos),
            new { renglon = RenglonR3(), idRenglonEditado = 987654 });

        res.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
    }

    private static List<JsonElement> Renglones(JsonElement body) => body.GetProperty("renglones").EnumerateArray().ToList();

    private static int? IdRenglon(JsonElement renglon) =>
        renglon.GetProperty("idRenglon").ValueKind == JsonValueKind.Null ? null : renglon.GetProperty("idRenglon").GetInt32();

    [Fact]
    public async Task VistaPrevia_R3EnCaptura_DevuelveUnRenglonPorGuardadoMasElDeCapturaConCostoYEstado()
    {
        var doc = await SembrarAsync();
        var client = CrearClienteAutenticado(TokenPruebas.GenerarTokenUsuarioA());

        var res = await client.PostAsJsonAsync(Ruta(doc.IdEnsamblePos), new { renglon = RenglonR3() });

        res.StatusCode.ShouldBe(HttpStatusCode.OK);
        var renglones = Renglones(await LeerAsync(res));
        renglones.Select(IdRenglon).ShouldBe([doc.IdR1, doc.IdR2, (int?)null]);
        renglones.Select(r => r.GetProperty("idPlatillo").GetInt32()).ShouldBe([Tipico, LosAltos, CordonBleu]);
        renglones.Select(r => r.GetProperty("cantidad").GetDecimal()).ShouldBe([3m, 2m, 2m]);
        renglones.Select(r => r.GetProperty("costo").GetDecimal()).ShouldBe([29.21784m, 27.17280m, 30.81340m]);
        renglones.ShouldAllBe(r => r.GetProperty("estado").GetString() == "ConFormula");
        renglones.Select(r => r.GetProperty("tieneFaltante").GetBoolean()).ShouldBe([false, true, false]);

        var opcionesR3 = renglones[2].GetProperty("opciones").EnumerateArray().ToList();
        opcionesR3.Select(o => (o.GetProperty("idOpcionTipo").GetString(), o.GetProperty("idArticulo").GetInt32()))
            .ShouldBe(OpcionesR3.Select(o => (o.Tipo, o.Articulo)), ignoreOrder: true);
        opcionesR3.Single(o => o.GetProperty("idArticulo").GetInt32() == PanSinMantequilla)
            .GetProperty("estado").GetString().ShouldBe("SinFormula");

        var opcionesR2 = renglones[1].GetProperty("opciones").EnumerateArray().ToList();
        opcionesR2.Single(o => o.GetProperty("idArticulo").GetInt32() == HuevosRevueltos)
            .GetProperty("estado").GetString().ShouldBe("SinFormula");
        opcionesR2.Where(o => o.GetProperty("tieneFaltante").GetBoolean()).ShouldHaveSingleItem()
            .GetProperty("idArticulo").GetInt32().ShouldBe(FrijolParado);
    }

    [Fact]
    public async Task VistaPrevia_CostoPorRenglon_SumaComoElCostoDeItemsDentroDeLaTolerancia()
    {
        var doc = await SembrarAsync();
        var client = CrearClienteAutenticado(TokenPruebas.GenerarTokenUsuarioA());

        var res = await client.PostAsJsonAsync(Ruta(doc.IdEnsamblePos), new { renglon = RenglonR3() });

        var body = await LeerAsync(res);
        var suma = Renglones(body).Sum(r => r.GetProperty("costo").GetDecimal());
        var itemsConFormula = body.GetProperty("porItem").EnumerateArray()
            .Count(i => i.GetProperty("estado").GetString() == "ConFormula");
        var tolerancia = 0.00001m * itemsConFormula;

        // Σ renglones 87.20404 contra sumaPorItem 87.20402 y montoTotal 87.20401: difieren por el redondeo de cada ítem.
        suma.ShouldBe(87.20404m);
        Math.Abs(suma - Monto(body, "sumaPorItem")).ShouldBeLessThanOrEqualTo(tolerancia);
        Math.Abs(suma - Monto(body, "montoTotal")).ShouldBeLessThanOrEqualTo(tolerancia);
    }

    [Fact]
    public async Task VistaPrevia_EditandoR3_ElRenglonEnCapturaReemplazaAlGuardadoConIdNulo()
    {
        var doc = await SembrarAsync(conR3: true);
        var client = CrearClienteAutenticado(TokenPruebas.GenerarTokenUsuarioA());

        var res = await client.PostAsJsonAsync(Ruta(doc.IdEnsamblePos),
            new { renglon = RenglonR3(), idRenglonEditado = doc.IdR3 });

        res.StatusCode.ShouldBe(HttpStatusCode.OK);
        var renglones = Renglones(await LeerAsync(res));
        renglones.Select(IdRenglon).ShouldBe([doc.IdR1, doc.IdR2, (int?)null]);
        renglones[2].GetProperty("costo").GetDecimal().ShouldBe(30.81340m);
    }

    [Fact]
    public async Task VistaPrevia_SinRenglonEnCaptura_DevuelveSoloLosGuardadosEnOrdenDeIdRenglon()
    {
        var doc = await SembrarAsync(conR3: true);
        var client = CrearClienteAutenticado(TokenPruebas.GenerarTokenUsuarioA());

        var res = await client.PostAsJsonAsync(Ruta(doc.IdEnsamblePos), new { });

        res.StatusCode.ShouldBe(HttpStatusCode.OK);
        var renglones = Renglones(await LeerAsync(res));
        renglones.Select(IdRenglon).ShouldBe([doc.IdR1, doc.IdR2, doc.IdR3]);
        renglones.Select(r => r.GetProperty("costo").GetDecimal()).ShouldBe([29.21784m, 27.17280m, 30.81340m]);
    }
}
