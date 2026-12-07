using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Features.Tests.Infraestructura;
using Microsoft.Data.SqlClient;
using mix4_product_assembly_service.Features.Catalogos.ObtenerOpcionesPlatillo;
using Shouldly;
using Xunit;

namespace Features.Tests.Catalogos;

public class ObtenerOpcionesPlatilloTests : IClassFixture<BaseDatosFixture>
{
    private readonly BaseDatosFixture _fixture;
    private readonly ApiFactory _factory;

    public ObtenerOpcionesPlatilloTests(BaseDatosFixture fixture)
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

    /// <summary>Da fórmula autorizada a los artículos de opción de la siembra base, sin tocar el resto de pruebas.</summary>
    private async Task SembrarFormulasDeOpcionesAsync()
    {
        await using var conn = new SqlConnection(_fixture.ConnectionString);
        await conn.OpenAsync();
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            INSERT INTO dbo.Pro_Formulacion (IdArticulo, IdEstado, Debaja)
            SELECT a.IdArticulo, 4, NULL
            FROM dbo.Gen_Articulo a
            WHERE a.IdArticulo IN (6469, 6540, 6541, 18817, 6584, 6608, 9248, 18182, 15393, 27949,
                                   6545, 27738, 27739, 80601, 80602, 80603, 80604)
              AND NOT EXISTS (SELECT 1 FROM dbo.Pro_Formulacion f WHERE f.IdArticulo = a.IdArticulo AND f.IdEstado = 4 AND f.Debaja IS NULL);
            """;
        await cmd.ExecuteNonQueryAsync();
    }

    [Fact]
    public async Task ObtenerOpcionesPlatillo_SinToken_Devuelve401()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/api/ensambles/catalogos/platos-fuertes/15709/opciones");

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task ObtenerOpcionesPlatillo_IdPlatillo0_Devuelve400()
    {
        var client = CrearClienteAutenticado(TokenPruebas.GenerarTokenUsuarioA());

        var response = await client.GetAsync("/api/ensambles/catalogos/platos-fuertes/0/opciones");

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task ObtenerOpcionesPlatillo_PlatilloSinFormula_Devuelve404()
    {
        var client = CrearClienteAutenticado(TokenPruebas.GenerarTokenUsuarioA());

        // 80600 no tiene fórmula en Pro_Formulacion
        var response = await client.GetAsync("/api/ensambles/catalogos/platos-fuertes/80600/opciones");

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task ObtenerOpcionesPlatillo_PlatilloInexistente_Devuelve404()
    {
        var client = CrearClienteAutenticado(TokenPruebas.GenerarTokenUsuarioA());

        var response = await client.GetAsync("/api/ensambles/catalogos/platos-fuertes/99999/opciones");

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task ObtenerOpcionesPlatillo_PlatilloConFormulaSinOpciones_DevuelveListaVacia()
    {
        await using (var conn = new Microsoft.Data.SqlClient.SqlConnection(_fixture.ConnectionString))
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

        var client = CrearClienteAutenticado(TokenPruebas.GenerarTokenUsuarioA());

        var response = await client.GetAsync("/api/ensambles/catalogos/platos-fuertes/80699/opciones");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var tipos = await response.Content.ReadFromJsonAsync<List<OpcionTipoDto>>();
        tipos.ShouldNotBeNull();
        tipos.ShouldBeEmpty();
    }

    [Fact]
    public async Task ObtenerOpcionesPlatillo_15709_Devuelve3TiposConOpciones()
    {
        await SembrarFormulasDeOpcionesAsync();
        var client = CrearClienteAutenticado(TokenPruebas.GenerarTokenUsuarioA());

        var response = await client.GetAsync("/api/ensambles/catalogos/platos-fuertes/15709/opciones");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var tipos = await response.Content.ReadFromJsonAsync<List<OpcionTipoDto>>();
        tipos.ShouldNotBeNull();
        tipos.Count.ShouldBe(3);

        foreach (var tipo in tipos)
        {
            tipo.IdOpcionTipo.ShouldNotBeNullOrWhiteSpace();
            tipo.Nombre.ShouldNotBeNullOrWhiteSpace();
            tipo.Opciones.ShouldNotBeEmpty();
        }
    }

    [Fact]
    public async Task ObtenerOpcionesPlatillo_6508_CordonBleu_Devuelve6TiposConOpciones()
    {
        await SembrarFormulasDeOpcionesAsync();
        var client = CrearClienteAutenticado(TokenPruebas.GenerarTokenUsuarioA());

        var response = await client.GetAsync("/api/ensambles/catalogos/platos-fuertes/6508/opciones");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var tipos = await response.Content.ReadFromJsonAsync<List<OpcionTipoDto>>();
        tipos.ShouldNotBeNull();
        tipos.Count.ShouldBe(6);

        foreach (var tipo in tipos)
        {
            tipo.IdOpcionTipo.ShouldNotBeNullOrWhiteSpace();
            tipo.Nombre.ShouldNotBeNullOrWhiteSpace();
            tipo.Opciones.ShouldNotBeEmpty();
        }
    }

    private const int PlatilloMixto = 80620;
    private const string AliasMixto = "80620000-0000-0000-0000-000000000620";
    private const string TipoBebida = "dd1391bb-c488-11e2-a2ad-002719b373e4";
    private const string TipoPan = "eb1e3724-c488-11e2-a2ad-002719b373e4";

    private async Task SembrarPlatilloConOpcionSinFormulaAsync()
    {
        await using var conn = new SqlConnection(_fixture.ConnectionString);
        await conn.OpenAsync();
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            IF NOT EXISTS (SELECT 1 FROM dbo.Gen_Articulo WHERE IdArticulo = 80620)
            BEGIN
                INSERT INTO dbo.Gen_Articulo (IdArticulo, Codigo, Nombre, AliasPos, IdCategoriaArticulo, Costo, Precio, Debaja) VALUES
                (80620, '80620', 'Platillo de prueba con opciones sin formulacion', '80620000-0000-0000-0000-000000000620', 19, 0, 40, NULL),
                (80621, '80621', 'Opcion sin formulacion bebida', '80621000-0000-0000-0000-000000000621', NULL, 0, 0, NULL),
                (80622, '80622', 'Opcion sin formulacion pan', '80622000-0000-0000-0000-000000000622', NULL, 0, 0, NULL),
                (80623, '80623', 'Opcion con formulacion dada de baja', '80623000-0000-0000-0000-000000000623', NULL, 0, 0, NULL);
                INSERT INTO dbo.Pro_Formulacion (IdArticulo, IdEstado, Debaja) VALUES
                (80620, 4, NULL), (80623, 4, '2024-01-01'), (80622, 2, NULL);
                INSERT INTO dbo.Pos_Opcion (IdOpcion, IdArticuloPadre, IdOpcionTipo, IdArticulo, Debaja) VALUES
                ('O9-1', '80620000-0000-0000-0000-000000000620', 'dd1391bb-c488-11e2-a2ad-002719b373e4', '87e509a9-4a5e-11e4-aca1-5cd998f62b11', NULL),
                ('O9-2', '80620000-0000-0000-0000-000000000620', 'dd1391bb-c488-11e2-a2ad-002719b373e4', '80621000-0000-0000-0000-000000000621', NULL),
                ('O9-3', '80620000-0000-0000-0000-000000000620', 'dd1391bb-c488-11e2-a2ad-002719b373e4', '80623000-0000-0000-0000-000000000623', NULL),
                ('O9-4', '80620000-0000-0000-0000-000000000620', 'eb1e3724-c488-11e2-a2ad-002719b373e4', '80622000-0000-0000-0000-000000000622', NULL);
            END
            """;
        await cmd.ExecuteNonQueryAsync();
    }

    [Fact]
    public async Task ObtenerOpcionesPlatillo_OpcionSinFormulaAutorizada_NoApareceYElTipoSeConserva()
    {
        await SembrarFormulasDeOpcionesAsync();
        await SembrarPlatilloConOpcionSinFormulaAsync();
        var client = CrearClienteAutenticado(TokenPruebas.GenerarTokenUsuarioA());

        var response = await client.GetAsync($"/api/ensambles/catalogos/platos-fuertes/{PlatilloMixto}/opciones");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var tipos = await response.Content.ReadFromJsonAsync<List<OpcionTipoDto>>();
        tipos.ShouldNotBeNull();
        tipos.Count.ShouldBe(2);

        var bebida = tipos.Single(t => t.IdOpcionTipo == TipoBebida);
        bebida.Opciones.Select(o => o.IdArticulo).ShouldBe([6584]);

        var pan = tipos.Single(t => t.IdOpcionTipo == TipoPan);
        pan.Opciones.ShouldBeEmpty();
    }

    [Fact]
    public async Task ObtenerOpcionesPlatillo_ConFormulaEnTodas_ConservaOrdenYDatos()
    {
        await SembrarFormulasDeOpcionesAsync();
        var client = CrearClienteAutenticado(TokenPruebas.GenerarTokenUsuarioA());

        var response = await client.GetAsync("/api/ensambles/catalogos/platos-fuertes/15709/opciones");

        var tipos = (await response.Content.ReadFromJsonAsync<List<OpcionTipoDto>>())!;
        tipos.Select(t => t.Nombre).ShouldBe(["16 Pan con/sin mantequilla", "Bebida", "Guarnicion 1"]);
        tipos.Single(t => t.Nombre == "Bebida").Opciones.Select(o => o.Nombre)
            .ShouldBe(["Horchata", "Jamaica", "Jugo Pina", "Limonada cardamomo", "Mango pos", "Sabor Tamarindo"]);
    }
}
