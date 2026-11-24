using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Features.Tests.Infraestructura;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using mix4_product_assembly_service.Domain.EnsamblePos;
using mix4_product_assembly_service.Infrastructure.Persistence;
using Shouldly;
using Xunit;

namespace Features.Tests.EnsambleCafeteria;

[Collection("Eliminar")]
public class EliminarEnsamblePosRechazosTests : IAsyncLifetime
{
    private readonly BaseDatos004Fixture _fixture;
    private readonly ApiFactoryAplicar _factory;

    public EliminarEnsamblePosRechazosTests(BaseDatos004Fixture fixture)
    {
        _fixture = fixture;
        _factory = new ApiFactoryAplicar(fixture);
    }

    public Task InitializeAsync() => Task.CompletedTask;

    public async Task DisposeAsync()
    {
        await _factory.DisposeAsync();
    }

    private HttpClient CrearCliente(string? token = null)
    {
        var client = _factory.CreateClient();
        if (token is not null)
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    private EnsambleCafDbContext CrearDbContext()
    {
        var scope = _factory.Services.CreateScope();
        return scope.ServiceProvider.GetRequiredService<EnsambleCafDbContext>();
    }

    [Fact]
    public async Task Eliminar_EnsamblePosAplicado_Devuelve422ProblemDetails_YConservaDebajaNullYEstadoAplicado()
    {
        await Siembra1052.ExistenciasEsperanzaAsync(_fixture.ConnectionString);
        var idDoc = await Siembra1052.EnsamblePos1052Async(_fixture.ConnectionString, Siembra1052.Esperanza, TokenPruebas.UsuarioAId, Siembra1052.Gth);

        var client = CrearCliente(TokenPruebas.GenerarTokenUsuarioA());
        var resAplicar = await client.AplicarAsync(idDoc);
        resAplicar.StatusCode.ShouldBe(HttpStatusCode.OK);

        var resEliminar = await client.DeleteAsync($"/api/ensambles/pos/{idDoc}");
        resEliminar.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);

        var problem = await resEliminar.Content.ReadFromJsonAsync<JsonElement>();
        problem.GetProperty("status").GetInt32().ShouldBe(422);

        await using var db = CrearDbContext();
        var doc = await db.EnsamblesPos.IgnoreQueryFilters().FirstAsync(d => d.IdEnsamblePos == idDoc);
        doc.Debaja.ShouldBeNull();
        doc.Estado.ShouldBe(EstadoEnsamblePos.Aplicado);
    }

    [Fact]
    public async Task Eliminar_DosVeces_LaSegundaDevuelve404_YConservaLaPrimeraFechaDebaja()
    {
        var client = CrearCliente(TokenPruebas.GenerarTokenUsuarioA());

        var resDoc = await client.PostAsJsonAsync("/api/ensambles/pos", new { idBodega = 59 });
        resDoc.EnsureSuccessStatusCode();
        var idDoc = (await resDoc.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("idEnsamblePos").GetInt32();

        var res1 = await client.DeleteAsync($"/api/ensambles/pos/{idDoc}");
        res1.StatusCode.ShouldBe(HttpStatusCode.NoContent);

        await using var db = CrearDbContext();
        var doc = await db.EnsamblesPos.IgnoreQueryFilters().FirstAsync(d => d.IdEnsamblePos == idDoc);
        var primerDebaja = doc.Debaja;
        primerDebaja.ShouldNotBeNull();

        var res2 = await client.DeleteAsync($"/api/ensambles/pos/{idDoc}");
        res2.StatusCode.ShouldBe(HttpStatusCode.NotFound);

        await using var db2 = CrearDbContext();
        var doc2 = await db2.EnsamblesPos.IgnoreQueryFilters().FirstAsync(d => d.IdEnsamblePos == idDoc);
        doc2.Debaja.ShouldBe(primerDebaja);
    }

    [Fact]
    public async Task Eliminar_UsuarioB_SobreBodegaAsignadaSoloAUsuarioA_Devuelve404_SinCambios()
    {
        var clientA = CrearCliente(TokenPruebas.GenerarTokenUsuarioA());

        // Ensamble en bodega 59 (asignada al usuario A, no al usuario B)
        var resDoc = await clientA.PostAsJsonAsync("/api/ensambles/pos", new { idBodega = 59 });
        resDoc.EnsureSuccessStatusCode();
        var idDoc = (await resDoc.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("idEnsamblePos").GetInt32();

        var clientB = CrearCliente(TokenPruebas.GenerarTokenUsuarioB());
        var resEliminar = await clientB.DeleteAsync($"/api/ensambles/pos/{idDoc}");
        resEliminar.StatusCode.ShouldBe(HttpStatusCode.NotFound);

        await using var db = CrearDbContext();
        var doc = await db.EnsamblesPos.IgnoreQueryFilters().FirstAsync(d => d.IdEnsamblePos == idDoc);
        doc.Debaja.ShouldBeNull();
    }

    [Fact]
    public async Task Eliminar_SinToken_Devuelve401()
    {
        var clientAnonimo = CrearCliente(null);
        var response = await clientAnonimo.DeleteAsync("/api/ensambles/pos/1");
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task Eliminar_IdInvalido_Devuelve400(int idInvalido)
    {
        var client = CrearCliente(TokenPruebas.GenerarTokenUsuarioA());
        var response = await client.DeleteAsync($"/api/ensambles/pos/{idInvalido}");
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }
}
