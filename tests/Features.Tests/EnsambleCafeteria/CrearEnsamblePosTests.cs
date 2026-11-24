using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Features.Tests.Infraestructura;
using Microsoft.EntityFrameworkCore;
using mix4_product_assembly_service.Domain.EnsamblePos;
using mix4_product_assembly_service.Infrastructure.Persistence;
using Shouldly;
using Xunit;

namespace Features.Tests.EnsambleCafeteria;

public class CrearEnsamblePosTests : IClassFixture<BaseDatosFixture>
{
    private readonly BaseDatosFixture _fixture;
    private readonly ApiFactory _factory;

    public CrearEnsamblePosTests(BaseDatosFixture fixture)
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

    private EnsambleCafDbContext CrearDbContext()
    {
        var options = new DbContextOptionsBuilder<EnsambleCafDbContext>()
            .UseSqlServer(_fixture.ConnectionString, o =>
            {
                o.UseCompatibilityLevel(130);
                o.MigrationsHistoryTable("__EFMigrationsHistory_EnsambleCaf");
            })
            .Options;
        return new EnsambleCafDbContext(options);
    }

    [Fact]
    public async Task Crear_UsuarioA_EnBodega59_Devuelve201YPersisteEstado0UsuarioYFecha()
    {
        var client = CrearClienteAutenticado(TokenPruebas.GenerarTokenUsuarioA());

        var response = await client.PostAsJsonAsync("/api/ensambles/pos", new { idBodega = 59 });

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        var idEnsamblePos = body.GetProperty("idEnsamblePos").GetInt32();
        idEnsamblePos.ShouldBeGreaterThan(0);

        await using var db = CrearDbContext();
        var ensamblePos = await db.EnsamblesPos.FirstOrDefaultAsync(d => d.IdEnsamblePos == idEnsamblePos);
        ensamblePos.ShouldNotBeNull();
        ensamblePos.IdBodega.ShouldBe(59);
        ensamblePos.IdUsuario.ShouldBe(TokenPruebas.UsuarioAId);
        ensamblePos.Estado.ShouldBe(EstadoEnsamblePos.Borrador);
        ensamblePos.Fecha.Date.ShouldBe(DateTime.UtcNow.Date);
    }

    [Fact]
    public async Task Crear_SinToken_Devuelve401()
    {
        var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/ensambles/pos", new { idBodega = 59 });

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Crear_UsuarioA_EnBodega269Ajena_Devuelve403()
    {
        var client = CrearClienteAutenticado(TokenPruebas.GenerarTokenUsuarioA());

        var response = await client.PostAsJsonAsync("/api/ensambles/pos", new { idBodega = 269 });

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Crear_IdBodegaCero_Devuelve400()
    {
        var client = CrearClienteAutenticado(TokenPruebas.GenerarTokenUsuarioA());

        var response = await client.PostAsJsonAsync("/api/ensambles/pos", new { idBodega = 0 });

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Crear_CamposExtraIgnorados_ElServidorPoneFechaYUsuario()
    {
        var client = CrearClienteAutenticado(TokenPruebas.GenerarTokenUsuarioA());

        var response = await client.PostAsJsonAsync("/api/ensambles/pos", new
        {
            idBodega = 59,
            fecha = "2020-01-01T00:00:00",
            idUsuario = "hacker-guid",
            estado = 1,
            idTipoMov = 99
        });

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        var idEnsamblePos = body.GetProperty("idEnsamblePos").GetInt32();

        await using var db = CrearDbContext();
        var ensamblePos = await db.EnsamblesPos.FirstOrDefaultAsync(d => d.IdEnsamblePos == idEnsamblePos);
        ensamblePos.ShouldNotBeNull();
        ensamblePos.IdUsuario.ShouldBe(TokenPruebas.UsuarioAId);
        ensamblePos.Estado.ShouldBe(EstadoEnsamblePos.Borrador);
        ensamblePos.Fecha.Year.ShouldBe(DateTime.UtcNow.Year);
    }

    [Fact]
    public async Task Crear_DosEnsamblesElMismoDiaEn59_GeneraDosIdsDistintos()
    {
        var client = CrearClienteAutenticado(TokenPruebas.GenerarTokenUsuarioA());

        var res1 = await client.PostAsJsonAsync("/api/ensambles/pos", new { idBodega = 59 });
        var res2 = await client.PostAsJsonAsync("/api/ensambles/pos", new { idBodega = 59 });

        res1.StatusCode.ShouldBe(HttpStatusCode.Created);
        res2.StatusCode.ShouldBe(HttpStatusCode.Created);

        var body1 = await res1.Content.ReadFromJsonAsync<JsonElement>();
        var body2 = await res2.Content.ReadFromJsonAsync<JsonElement>();

        var id1 = body1.GetProperty("idEnsamblePos").GetInt32();
        var id2 = body2.GetProperty("idEnsamblePos").GetInt32();

        id1.ShouldNotBe(id2);
    }
}
