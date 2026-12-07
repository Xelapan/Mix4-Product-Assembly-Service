using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Features.Tests.Infraestructura;
using Microsoft.Data.SqlClient;
using mix4_product_assembly_service.Features.Catalogos.ObtenerPlatosFuertes;
using Shouldly;
using Xunit;

namespace Features.Tests.Catalogos;

public class ObtenerPlatosFuertesTests : IClassFixture<BaseDatosFixture>
{
    private readonly BaseDatosFixture _fixture;
    private readonly ApiFactory _factory;

    public ObtenerPlatosFuertesTests(BaseDatosFixture fixture)
    {
        _fixture = fixture;
        _factory = new ApiFactory(fixture);
    }

    private HttpClient CrearClienteAutenticado(string token)
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    [Fact]
    public async Task ObtenerPlatosFuertes_SinToken_Devuelve401()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/api/ensambles/catalogos/platos-fuertes");

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task ObtenerPlatosFuertes_ConToken_DevuelvePlatosFuertesValidosYExcluyeSinFormulaYSinOpciones()
    {
        // Asegurar que existe un platillo con fórmula pero sin opciones (80699)
        await using (var conn = new SqlConnection(_fixture.ConnectionString))
        {
            await conn.OpenAsync();
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = @"
                IF NOT EXISTS (SELECT 1 FROM dbo.Gen_Articulo WHERE IdArticulo = 80699)
                BEGIN
                    INSERT INTO dbo.Gen_Articulo (IdArticulo, Codigo, Nombre, AliasPos, IdCategoriaArticulo, Costo, Precio, Debaja)
                    VALUES (80699, 'SinOpciones', 'Platillo Sin Opciones', '80699000-0000-0000-0000-000000000000', 19, 0, 30.00000, NULL);
                    INSERT INTO dbo.Pro_Formulacion (IdArticulo, IdEstado, Debaja)
                    VALUES (80699, 4, NULL);
                END
            ";
            await cmd.ExecuteNonQueryAsync();
        }

        // El listado sin texto devuelve solo 5: cada plato se localiza buscando por su nombre.
        var platos = new List<PlatoFuerteDto>();
        foreach (var texto in new[] { "Plancha", "Cerdo", "Cordon", "Platillo Sin" })
            platos.AddRange(await ConsultarAsync($"?buscar={Uri.EscapeDataString(texto)}"));

        // Incluye 15709, 25523 y 6508
        var p15709 = platos.FirstOrDefault(p => p.IdArticulo == 15709);
        p15709.ShouldNotBeNull();
        p15709.Nombre.ShouldBe("Pollo a la Plancha");
        p15709.Precio.ShouldBe(38.50000m);

        var p25523 = platos.FirstOrDefault(p => p.IdArticulo == 25523);
        p25523.ShouldNotBeNull();
        p25523.Precio.ShouldBe(38.50000m);

        var p6508 = platos.FirstOrDefault(p => p.IdArticulo == 6508);
        p6508.ShouldNotBeNull();
        p6508.Precio.ShouldBe(55.00000m);

        // Excluye platillo sin fórmula (80600) e incluye platillo con fórmula sin opciones (80699)
        platos.ShouldNotContain(p => p.IdArticulo == 80600);
        platos.ShouldContain(p => p.IdArticulo == 80699);
    }

    private const string RutaPlatosFuertes = "/api/ensambles/catalogos/platos-fuertes";

    /// <summary>Platos de la siembra base que cumplen todos los filtros de plato fuerte.</summary>
    private static readonly string[] NombresBase = ["Pollo a la Plancha", "Chuleta Cerdo Salsa Champinon.", "Cordon Bleu"];

    /// <summary>Doce platos válidos con «taco» en el nombre (mayúsculas, minúsculas y largos repetidos).</summary>
    private static readonly string[] NombresTaco =
    [
        "Taco", "Taco Z", "taco y", "Tacos al pastor", "Tacos de pollo", "TACOS DE RES",
        "Mini tacos", "Super taco especial", "Taco campechano", "Tacos de camaron",
        "Tacos gobernador", "Tacos de cochinita pibil"
    ];

    private static IEnumerable<string> PorLargoYNombre(IEnumerable<string> nombres) =>
        nombres.OrderBy(n => n.Length).ThenBy(n => n, StringComparer.OrdinalIgnoreCase);

    private async Task SembrarPlatosTacoAsync()
    {
        await using var conn = new SqlConnection(_fixture.ConnectionString);
        await conn.OpenAsync();
        for (var i = 0; i < NombresTaco.Length; i++)
        {
            var id = 90001 + i;
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = """
                IF NOT EXISTS (SELECT 1 FROM dbo.Gen_Articulo WHERE IdArticulo = @id)
                BEGIN
                    INSERT INTO dbo.Gen_Articulo (IdArticulo, Codigo, Nombre, AliasPos, IdCategoriaArticulo, Costo, Precio, Debaja)
                    VALUES (@id, CAST(@id AS varchar(50)), @nombre, @alias, 19, 0, 10.00000, NULL);
                    INSERT INTO dbo.Pro_Formulacion (IdArticulo, IdEstado, Debaja) VALUES (@id, 4, NULL);
                    INSERT INTO dbo.Pos_Opcion (IdOpcion, IdArticuloPadre, IdOpcionTipo, IdArticulo, Debaja)
                    VALUES (CONCAT('TACO-', @id), @alias, '507f0241-5b99-11e3-871b-94de8058637a', 'a0b27b99-c491-11e2-a2ad-002719b373e4', NULL);
                END
                """;
            cmd.Parameters.AddWithValue("@id", id);
            cmd.Parameters.AddWithValue("@nombre", NombresTaco[i]);
            cmd.Parameters.AddWithValue("@alias", $"{id}000-0000-0000-0000-000000000000");
            await cmd.ExecuteNonQueryAsync();
        }
    }

    private async Task<List<PlatoFuerteDto>> ConsultarAsync(string consulta)
    {
        var client = CrearClienteAutenticado(TokenPruebas.GenerarTokenUsuarioA());
        var response = await client.GetAsync($"{RutaPlatosFuertes}{consulta}");
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        return (await response.Content.ReadFromJsonAsync<List<PlatoFuerteDto>>())!;
    }

    [Theory]
    [InlineData("")]
    [InlineData("?buscar=")]
    [InlineData("?buscar=%20%20")]
    public async Task ObtenerPlatosFuertes_SinBuscar_Devuelve5OrdenadosPorLargoYNombre(string consulta)
    {
        await SembrarPlatosTacoAsync();

        var platos = await ConsultarAsync(consulta);

        platos.Select(p => p.Nombre).ShouldBe(PorLargoYNombre([.. NombresBase, .. NombresTaco]).Take(5));
        platos.Count.ShouldBe(5);
    }

    [Theory]
    [InlineData("taco")]
    [InlineData("TACO")]
    [InlineData("  Taco  ")]
    public async Task ObtenerPlatosFuertes_ConBuscar_Devuelve10CoincidenciasSinImportarMayusculasOrdenadasPorLargoYNombre(string buscar)
    {
        await SembrarPlatosTacoAsync();

        var platos = await ConsultarAsync($"?buscar={Uri.EscapeDataString(buscar)}");

        platos.Count.ShouldBe(10);
        platos.ShouldAllBe(p => p.Nombre.Contains("taco", StringComparison.OrdinalIgnoreCase));
        platos.Select(p => p.Nombre).ShouldBe(PorLargoYNombre(NombresTaco).Take(10));
    }

    [Fact]
    public async Task ObtenerPlatosFuertes_ConBuscarConPocasCoincidencias_DevuelveSoloEsas()
    {
        await SembrarPlatosTacoAsync();

        var platos = await ConsultarAsync("?buscar=PLANCHA");

        platos.Select(p => p.Nombre).ShouldBe(["Pollo a la Plancha"]);
    }

    [Fact]
    public async Task ObtenerPlatosFuertes_ConBuscarSinCoincidencias_DevuelveListaVacia()
    {
        await SembrarPlatosTacoAsync();

        var platos = await ConsultarAsync("?buscar=zzzzinexistente");

        platos.ShouldBeEmpty();
    }

    [Fact]
    public async Task ObtenerPlatosFuertes_ConBuscarDeMasDe100Caracteres_Devuelve400()
    {
        var client = CrearClienteAutenticado(TokenPruebas.GenerarTokenUsuarioA());

        var response = await client.GetAsync($"{RutaPlatosFuertes}?buscar={new string('a', 101)}");

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task ObtenerPlatosFuertes_ConBuscarDe100CaracteresMasEspacios_Devuelve200()
    {
        var client = CrearClienteAutenticado(TokenPruebas.GenerarTokenUsuarioA());

        var response = await client.GetAsync($"{RutaPlatosFuertes}?buscar=%20{new string('a', 100)}%20");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task ObtenerPlatosFuertes_Regresion_ExcluyeArticuloSinFormulaAutorizadaYLimitaA5SinBuscar()
    {
        await SembrarPlatosTacoAsync();

        var sinBuscar = await ConsultarAsync("");
        var buscandoSinFormula = await ConsultarAsync($"?buscar={Uri.EscapeDataString("Platillo Sin Formula")}");

        sinBuscar.Count.ShouldBe(5);
        sinBuscar.ShouldNotContain(p => p.IdArticulo == 80600);
        buscandoSinFormula.ShouldBeEmpty();
    }
}
