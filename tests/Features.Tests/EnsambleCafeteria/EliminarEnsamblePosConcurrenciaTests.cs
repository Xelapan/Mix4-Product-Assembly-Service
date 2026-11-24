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
public class EliminarEnsamblePosConcurrenciaTests : IAsyncLifetime
{
    private readonly BaseDatos004Fixture _fixture;
    private readonly ApiFactoryAplicar _factory;

    public EliminarEnsamblePosConcurrenciaTests(BaseDatos004Fixture fixture)
    {
        _fixture = fixture;
        _factory = new ApiFactoryAplicar(fixture);
    }

    public Task InitializeAsync() => Task.CompletedTask;

    public async Task DisposeAsync()
    {
        await _factory.DisposeAsync();
    }

    private HttpClient CrearCliente()
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TokenPruebas.GenerarTokenUsuarioA("3096"));
        return client;
    }

    private EnsambleCafDbContext CrearDbContext()
    {
        var scope = _factory.Services.CreateScope();
        return scope.ServiceProvider.GetRequiredService<EnsambleCafDbContext>();
    }

    [Fact]
    public async Task Eliminar_20SolicitudesParalelas_ExactamenteUn204YDemas404()
    {
        var client = CrearCliente();
        var resDoc = await client.PostAsJsonAsync("/api/ensambles/pos", new { idBodega = 59 });
        resDoc.EnsureSuccessStatusCode();
        var idDoc = (await resDoc.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("idEnsamblePos").GetInt32();

        var clientes = Enumerable.Range(0, 20).Select(_ => CrearCliente()).ToList();

        var respuestas = await Task.WhenAll(clientes.Select(c => c.DeleteAsync($"/api/ensambles/pos/{idDoc}")));

        var codigos = respuestas.GroupBy(r => r.StatusCode).ToDictionary(g => g.Key, g => g.Count());
        var resumen = string.Join(", ", codigos.Select(c => $"{(int)c.Key}: {c.Value}"));

        codigos.GetValueOrDefault(HttpStatusCode.NoContent).ShouldBe(1, $"resumen: {resumen}");
        codigos.GetValueOrDefault(HttpStatusCode.NotFound).ShouldBe(19, $"resumen: {resumen}");

        await using var db = CrearDbContext();
        var doc = await db.EnsamblesPos.IgnoreQueryFilters().FirstAsync(d => d.IdEnsamblePos == idDoc);
        doc.Debaja.ShouldNotBeNull();
        doc.Estado.ShouldBe(EstadoEnsamblePos.Borrador);
    }

    [Fact]
    public async Task AplicarYEliminar_EnParalelo_GanaElPrimeroDeterminista_5Veces()
    {
        for (int i = 0; i < 5; i++)
        {
            await Siembra1052.ExistenciasEsperanzaAsync(_fixture.ConnectionString);
            var idDoc = await Siembra1052.EnsamblePos1052Async(_fixture.ConnectionString, Siembra1052.Esperanza, TokenPruebas.UsuarioAId, Siembra1052.Gth);

            var clienteAplicar = CrearCliente();
            var clienteEliminar = CrearCliente();

            var taskAplicar = clienteAplicar.AplicarAsync(idDoc);
            var taskEliminar = clienteEliminar.DeleteAsync($"/api/ensambles/pos/{idDoc}");

            await Task.WhenAll(taskAplicar, taskEliminar);

            var resAplicar = await taskAplicar;
            var resEliminar = await taskEliminar;

            // Invariante de integridad: nunca un ensamble con Estado Aplicado y Debaja no null
            await using var db = CrearDbContext();
            var doc = await db.EnsamblesPos.IgnoreQueryFilters().FirstAsync(d => d.IdEnsamblePos == idDoc);
            if (doc.Estado == EstadoEnsamblePos.Aplicado)
            {
                doc.Debaja.ShouldBeNull("Si quedó aplicado, Debaja debe ser null");
            }
            if (doc.Debaja != null)
            {
                doc.Estado.ShouldBe(EstadoEnsamblePos.Borrador, "Si quedó eliminado, Estado debe ser Borrador");
            }

            var movimientos = await ConsultasAplicar.MovimientosDeEnsamblePosAsync(_fixture.ConnectionString, idDoc);

            if (resAplicar.StatusCode == HttpStatusCode.OK)
            {
                resEliminar.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
                movimientos.Count.ShouldBe(5);
            }
            else
            {
                resEliminar.StatusCode.ShouldBe(HttpStatusCode.NoContent);
                resAplicar.StatusCode.ShouldBe(HttpStatusCode.NotFound);
                movimientos.Count.ShouldBe(0);
            }
        }
    }
}
