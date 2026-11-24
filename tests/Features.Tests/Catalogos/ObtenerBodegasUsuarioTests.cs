using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Features.Tests.Infraestructura;
using Microsoft.Data.SqlClient;
using mix4_product_assembly_service.Features.Catalogos.ObtenerBodegasUsuario;
using Shouldly;
using Xunit;

namespace Features.Tests.Catalogos;

public class ObtenerBodegasUsuarioTests : IClassFixture<BaseDatosFixture>
{
    private readonly BaseDatosFixture _fixture;
    private readonly ApiFactory _factory;

    public ObtenerBodegasUsuarioTests(BaseDatosFixture fixture)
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
    public async Task ObtenerBodegas_SinToken_Devuelve401()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/api/ensambles/catalogos/bodegas");

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task ObtenerBodegas_UsuarioA_DevuelveSoloBodega59()
    {
        var client = CrearClienteAutenticado(TokenPruebas.GenerarTokenUsuarioA());

        var response = await client.GetAsync("/api/ensambles/catalogos/bodegas");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var bodegas = await response.Content.ReadFromJsonAsync<List<BodegaDto>>();
        bodegas.ShouldNotBeNull();
        bodegas.Count.ShouldBe(1);
        bodegas[0].IdEntidad.ShouldBe(59);
        bodegas[0].Codigo.ShouldBe("111CAF");
        bodegas[0].Nombre.ShouldBe("Cafeteria Esperanza");
    }

    [Fact]
    public async Task ObtenerBodegas_UsuarioB_DevuelveSoloBodega269()
    {
        var client = CrearClienteAutenticado(TokenPruebas.GenerarTokenUsuarioB());

        var response = await client.GetAsync("/api/ensambles/catalogos/bodegas");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var bodegas = await response.Content.ReadFromJsonAsync<List<BodegaDto>>();
        bodegas.ShouldNotBeNull();
        bodegas.Count.ShouldBe(1);
        bodegas[0].IdEntidad.ShouldBe(269);
        bodegas[0].Codigo.ShouldBe("101CAF");
        bodegas[0].Nombre.ShouldBe("Cafeteria Parque Central");
    }

    [Fact]
    public async Task ObtenerBodegas_MuestraCodigoEnMayusculaOReemplazaPorNombre_OrdenadoPorElTextoMostrado()
    {
        const string usuario = "e5555555-5555-5555-5555-555555555555";
        await SembrarBodegasDelUsuarioAsync(usuario);
        var client = CrearClienteAutenticado(TokenPruebas.GenerarToken(usuario, "Usuario Codigos"));

        var response = await client.GetAsync("/api/ensambles/catalogos/bodegas");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var bodegas = await response.Content.ReadFromJsonAsync<List<BodegaDto>>();
        bodegas.ShouldNotBeNull();

        // Orden por el texto mostrado: «BETA BODEGA» (sin código) antes que «ZZ9»; por nombre sería al revés.
        bodegas.Select(b => b.IdEntidad).ShouldBe([99942, 99941]);
        bodegas.Select(b => b.Codigo).ShouldBe(["BETA BODEGA", "ZZ9"]);
        bodegas.Select(b => b.Nombre).ShouldBe(["Beta Bodega", "Alfa Bodega"]);
    }

    private async Task SembrarBodegasDelUsuarioAsync(string idUsuario)
    {
        await using var conn = new SqlConnection(_fixture.ConnectionString);
        await conn.OpenAsync();
        await using var cmd = new SqlCommand("""
            IF NOT EXISTS (SELECT 1 FROM dbo.Gen_Entidad WHERE IdEntidad = 99941)
            BEGIN
                INSERT INTO dbo.Gen_Entidad (IdEntidad, Codigo, Nombre, IdTipoEntidad, IdEmpresa, IdTipoBodega, Debaja)
                VALUES (99941, '  zz9 ', 'Alfa Bodega', 5, 1, NULL, NULL),
                       (99942, NULL, 'Beta Bodega', 5, 1, NULL, NULL);
                INSERT INTO dbo.Sis_UsuarioEntidades (IdUsuario, IdEntidad, IdTipo)
                VALUES (@usuario, 99941, 2), (@usuario, 99942, 2);
            END
            """, conn);
        cmd.Parameters.AddWithValue("@usuario", idUsuario);
        await cmd.ExecuteNonQueryAsync();
    }
}
