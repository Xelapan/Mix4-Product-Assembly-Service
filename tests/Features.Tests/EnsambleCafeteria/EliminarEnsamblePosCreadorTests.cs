using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Features.Tests.Infraestructura;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using mix4_product_assembly_service.Infrastructure.Persistence;
using Shouldly;
using Xunit;

namespace Features.Tests.EnsambleCafeteria;

[Collection("Eliminar")]
public class EliminarEnsamblePosCreadorTests : IAsyncLifetime
{
    private const string UsuarioCompaneroId = "d5555555-5555-5555-5555-555555555555";

    private readonly BaseDatos004Fixture _fixture;
    private readonly ApiFactoryConConfiguracion _factoryDesactivado;
    private readonly ApiFactoryConConfiguracion _factoryActivado;

    private sealed class ApiFactoryConConfiguracion(BaseDatos004Fixture fixture, bool soloCreador) : ApiFactoryAplicar(fixture)
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            base.ConfigureWebHost(builder);
            builder.ConfigureAppConfiguration((_, config) =>
            {
                config.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["Eliminacion:SoloCreador"] = soloCreador ? "true" : "false"
                });
            });
        }
    }

    public EliminarEnsamblePosCreadorTests(BaseDatos004Fixture fixture)
    {
        _fixture = fixture;
        _factoryDesactivado = new ApiFactoryConConfiguracion(fixture, soloCreador: false);
        _factoryActivado = new ApiFactoryConConfiguracion(fixture, soloCreador: true);
    }

    public async Task InitializeAsync()
    {
        await using var conn = new SqlConnection(_fixture.ConnectionString);
        await conn.OpenAsync();
        await using var cmd = new SqlCommand("""
            IF NOT EXISTS (SELECT 1 FROM dbo.Sis_UsuarioEntidades WHERE IdUsuario = @u AND IdEntidad = 59 AND IdTipo = 2)
                INSERT INTO dbo.Sis_UsuarioEntidades (IdUsuario, IdEntidad, IdTipo)
                VALUES (@u, 59, 2);
        """, conn);
        cmd.Parameters.AddWithValue("@u", UsuarioCompaneroId);
        await cmd.ExecuteNonQueryAsync();
    }

    public async Task DisposeAsync()
    {
        await _factoryDesactivado.DisposeAsync();
        await _factoryActivado.DisposeAsync();
    }

    private static HttpClient CrearCliente(ApiFactory factory, string token)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    private EnsambleCafDbContext CrearDbContext()
    {
        var scope = _factoryActivado.Services.CreateScope();
        return scope.ServiceProvider.GetRequiredService<EnsambleCafDbContext>();
    }

    private static string TokenCompanero() =>
        TokenPruebas.GenerarToken(UsuarioCompaneroId, "Usuario Companero Cafeteria Esperanza");

    [Fact]
    public async Task ConSoloCreadorFalse_UsuarioCompaneroDeMismaBodega_EliminaBorradorDeUsuarioA_Devuelve204()
    {
        var clientA = CrearCliente(_factoryDesactivado, TokenPruebas.GenerarTokenUsuarioA());
        var resDoc = await clientA.PostAsJsonAsync("/api/ensambles/pos", new { idBodega = 59 });
        resDoc.EnsureSuccessStatusCode();
        var idDoc = (await resDoc.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("idEnsamblePos").GetInt32();

        var clientCompanero = CrearCliente(_factoryDesactivado, TokenCompanero());
        var resEliminar = await clientCompanero.DeleteAsync($"/api/ensambles/pos/{idDoc}");
        resEliminar.StatusCode.ShouldBe(HttpStatusCode.NoContent);

        await using var db = CrearDbContext();
        var doc = await db.EnsamblesPos.IgnoreQueryFilters().FirstAsync(d => d.IdEnsamblePos == idDoc);
        doc.Debaja.ShouldNotBeNull();
    }

    [Fact]
    public async Task ConSoloCreadorTrue_CompaneroRecibe403YEnsambleSigueActivo_CreadorPuedeEliminarCon204()
    {
        var clientA = CrearCliente(_factoryActivado, TokenPruebas.GenerarTokenUsuarioA());
        var resDoc = await clientA.PostAsJsonAsync("/api/ensambles/pos", new { idBodega = 59 });
        resDoc.EnsureSuccessStatusCode();
        var idDoc = (await resDoc.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("idEnsamblePos").GetInt32();

        var clientCompanero = CrearCliente(_factoryActivado, TokenCompanero());
        var resEliminarCompanero = await clientCompanero.DeleteAsync($"/api/ensambles/pos/{idDoc}");
        resEliminarCompanero.StatusCode.ShouldBe(HttpStatusCode.Forbidden);

        var problem = await resEliminarCompanero.Content.ReadFromJsonAsync<JsonElement>();
        problem.GetProperty("status").GetInt32().ShouldBe(403);
        problem.GetProperty("detail").GetString().ShouldContain("creó el ensamble");

        await using (var db = CrearDbContext())
        {
            var docActivo = await db.EnsamblesPos.IgnoreQueryFilters().FirstAsync(d => d.IdEnsamblePos == idDoc);
            docActivo.Debaja.ShouldBeNull();
        }

        var resEliminarA = await clientA.DeleteAsync($"/api/ensambles/pos/{idDoc}");
        resEliminarA.StatusCode.ShouldBe(HttpStatusCode.NoContent);

        await using (var db2 = CrearDbContext())
        {
            var docEliminado = await db2.EnsamblesPos.IgnoreQueryFilters().FirstAsync(d => d.IdEnsamblePos == idDoc);
            docEliminado.Debaja.ShouldNotBeNull();
        }
    }

    [Fact]
    public async Task ConSoloCreadorTrue_EnsambleDeBodegaAjena_Devuelve404AntesDeVerificarCreador()
    {
        var clientB = CrearCliente(_factoryActivado, TokenPruebas.GenerarTokenUsuarioB());
        var resDoc = await clientB.PostAsJsonAsync("/api/ensambles/pos", new { idBodega = 269 });
        resDoc.EnsureSuccessStatusCode();
        var idDoc = (await resDoc.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("idEnsamblePos").GetInt32();

        // Usuario A (no tiene bodega 269) intenta eliminar: debe dar 404 (bodega se revisa antes que creador)
        var clientA = CrearCliente(_factoryActivado, TokenPruebas.GenerarTokenUsuarioA());
        var resEliminar = await clientA.DeleteAsync($"/api/ensambles/pos/{idDoc}");
        resEliminar.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }
}
