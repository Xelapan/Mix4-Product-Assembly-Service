using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Features.Tests.Infraestructura;
using Microsoft.Data.SqlClient;
using mix4_product_assembly_service.Features.Catalogos.ObtenerBodegasUsuario;
using Shouldly;
using Xunit;

namespace Features.Tests.Catalogos;

public class ObtenerBodegasDestinoTests : IClassFixture<BaseDatosFixture>
{
    private readonly BaseDatosFixture _fixture;
    private readonly ApiFactory _factory;

    public ObtenerBodegasDestinoTests(BaseDatosFixture fixture)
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
    public async Task ObtenerBodegasDestino_SinToken_Devuelve401()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/api/ensambles/catalogos/destinos");

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task ObtenerBodegasDestino_ConToken_Incluye70373Y59_ExcluyeTipo20YDebaja()
    {
        var client = CrearClienteAutenticado(TokenPruebas.GenerarTokenUsuarioA());

        var response = await client.GetAsync("/api/ensambles/catalogos/destinos");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var destinos = await response.Content.ReadFromJsonAsync<List<BodegaDto>>();
        destinos.ShouldNotBeNull();

        // Debe incluir 70373 (tipo 19) y 59 (tipo 5)
        destinos.ShouldContain(d => d.IdEntidad == 70373);
        destinos.ShouldContain(d => d.IdEntidad == 59);

        // Debe excluir 99920 (tipo 20) y 60 (dada de baja)
        destinos.ShouldNotContain(d => d.IdEntidad == 99920);
        destinos.ShouldNotContain(d => d.IdEntidad == 60);
    }

    [Fact]
    public async Task ObtenerBodegasDestino_MuestraCodigoEnMayusculaOReemplazaPorNombre_OrdenadoPorElTextoMostrado()
    {
        await SembrarDestinosAsync();
        var client = CrearClienteAutenticado(TokenPruebas.GenerarTokenUsuarioA());

        var response = await client.GetAsync("/api/ensambles/catalogos/destinos");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var destinos = await response.Content.ReadFromJsonAsync<List<BodegaDto>>();
        destinos.ShouldNotBeNull();

        var conCodigoMinuscula = destinos.Single(d => d.IdEntidad == 99943);
        conCodigoMinuscula.Codigo.ShouldBe("GTH2");
        conCodigoMinuscula.Nombre.ShouldBe("Alfa destino");

        var sinCodigo = destinos.Single(d => d.IdEntidad == 99944);
        sinCodigo.Codigo.ShouldBe("ZETA DESTINO");
        sinCodigo.Nombre.ShouldBe("Zeta destino");

        destinos.Single(d => d.IdEntidad == 70373).Codigo.ShouldBe("GTH");
        destinos.Single(d => d.IdEntidad == 59).Codigo.ShouldBe("111CAF");

        // Por nombre «Alfa destino» iría antes que «GTH»; por el código mostrado («GTH2») va después.
        var codigos = destinos.Select(d => d.Codigo!).ToList();
        codigos.ShouldBe(codigos.OrderBy(c => c, StringComparer.Ordinal).ToList());
        codigos.IndexOf("GTH2").ShouldBeGreaterThan(codigos.IndexOf("GTH"));
    }

    private static Dictionary<string, string?> Configuracion(int[] tipos, int[] entidades)
    {
        var valores = new Dictionary<string, string?>
        {
            ["Destinos:TiposEntidad"] = tipos.Length == 0 ? "" : null,
            ["Destinos:Entidades"] = entidades.Length == 0 ? "" : null
        };
        for (var i = 0; i < tipos.Length; i++) valores[$"Destinos:TiposEntidad:{i}"] = tipos[i].ToString();
        for (var i = 0; i < entidades.Length; i++) valores[$"Destinos:Entidades:{i}"] = entidades[i].ToString();
        return valores;
    }

    private async Task<List<BodegaDto>> ConsultarAsync(Dictionary<string, string?> configuracion)
    {
        using var factory = new ApiFactory(_fixture, configuracion);
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TokenPruebas.GenerarTokenUsuarioA());

        var response = await client.GetAsync("/api/ensambles/catalogos/destinos");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        return (await response.Content.ReadFromJsonAsync<List<BodegaDto>>())!;
    }

    [Fact]
    public async Task ObtenerBodegasDestino_SinTiposYConEntidades_DevuelveSoloEsasDeAltaSinRepetirYEnMayuscula()
    {
        await SembrarEntidadesDeListaAsync();

        var destinos = await ConsultarAsync(Configuracion([], [179, 188, 14140, 169, 179, 178, 999999]));

        destinos.Select(d => d.IdEntidad).OrderBy(i => i).ShouldBe([169, 179, 188, 14140]);
        destinos.Single(d => d.IdEntidad == 179).Codigo.ShouldBe("ENT179");
    }

    [Fact]
    public async Task ObtenerBodegasDestino_ConTipoPermitidoYEntidadExtra_DevuelveLaUnionSinRepetir()
    {
        await SembrarEntidadesDeListaAsync();

        var destinos = await ConsultarAsync(Configuracion([19], [179, 70373]));

        destinos.Select(d => d.IdEntidad).OrderBy(i => i).ShouldBe([179, 70373]);
    }

    [Fact]
    public async Task ObtenerBodegasDestino_ConTiposYEntidadesVacios_DevuelveListaVacia()
    {
        await SembrarEntidadesDeListaAsync();

        var destinos = await ConsultarAsync(Configuracion([], []));

        destinos.ShouldBeEmpty();
    }

    private async Task SembrarEntidadesDeListaAsync()
    {
        await using var conn = new SqlConnection(_fixture.ConnectionString);
        await conn.OpenAsync();
        await using var cmd = new SqlCommand("""
            IF NOT EXISTS (SELECT 1 FROM dbo.Gen_Entidad WHERE IdEntidad = 179)
                INSERT INTO dbo.Gen_Entidad (IdEntidad, Codigo, Nombre, IdTipoEntidad, IdEmpresa, IdTipoBodega, Debaja)
                VALUES (179, ' ent179 ', 'Entidad 179', 8, 1, NULL, NULL),
                       (188, 'ent188', 'Entidad 188', 8, 1, NULL, NULL),
                       (14140, 'ent14140', 'Entidad 14140', 8, 1, NULL, NULL),
                       (169, 'ent169', 'Entidad 169', 8, 1, NULL, NULL),
                       (178, 'ent178', 'Entidad 178 de baja', 8, 1, NULL, '2023-11-07 10:43:45');
            """, conn);
        await cmd.ExecuteNonQueryAsync();
    }

    private async Task SembrarDestinosAsync()
    {
        await using var conn = new SqlConnection(_fixture.ConnectionString);
        await conn.OpenAsync();
        await using var cmd = new SqlCommand("""
            IF NOT EXISTS (SELECT 1 FROM dbo.Gen_Entidad WHERE IdEntidad = 99943)
                INSERT INTO dbo.Gen_Entidad (IdEntidad, Codigo, Nombre, IdTipoEntidad, IdEmpresa, IdTipoBodega, Debaja)
                VALUES (99943, '  gth2 ', 'Alfa destino', 19, 1, NULL, NULL),
                       (99944, NULL, 'Zeta destino', 19, 1, NULL, NULL);
            """, conn);
        await cmd.ExecuteNonQueryAsync();
    }
}
