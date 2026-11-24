using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Features.Tests.Infraestructura;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using mix4_product_assembly_service.Infrastructure.Persistence;
using Shouldly;
using Xunit;

namespace Features.Tests.EnsambleCafeteria;

[Collection("Eliminar")]
public class EliminarEnsamblePosTests : IAsyncLifetime
{
    private static readonly DateTimeOffset InstanteFijoUtc = new(2026, 10, 28, 16, 30, 0, TimeSpan.Zero);
    public static readonly DateTime HoraGuatemalaEsperada = new(2026, 10, 28, 10, 30, 0);

    private readonly BaseDatos004Fixture _fixture;
    private readonly WebApplicationFactoryCustom _factory;

    private sealed class WebApplicationFactoryCustom(BaseDatos004Fixture fixture) : ApiFactoryAplicar(fixture)
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            base.ConfigureWebHost(builder);
            builder.ConfigureTestServices(services =>
            {
                services.Replace(ServiceDescriptor.Singleton<TimeProvider>(new RelojFijo(InstanteFijoUtc)));
            });
        }
    }

    public EliminarEnsamblePosTests(BaseDatos004Fixture fixture)
    {
        _fixture = fixture;
        _factory = new WebApplicationFactoryCustom(fixture);
    }

    public Task InitializeAsync() => Task.CompletedTask;

    public async Task DisposeAsync()
    {
        await _factory.DisposeAsync();
    }

    private HttpClient CrearCliente(string token)
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    private EnsambleCafDbContext CrearDbContext()
    {
        var scope = _factory.Services.CreateScope();
        return scope.ServiceProvider.GetRequiredService<EnsambleCafDbContext>();
    }

    private static readonly string[] TablasLegadas =
    [
        "Inv_Movimiento", "Inv_MovimientoDetalle", "Inv_Existencias", "Inv_BitacoraExistenciasNegativas", "Pro_Ensamble"
    ];

    private async Task<Dictionary<string, int>> ObtenerConteosTablasLegadasAsync()
    {
        await using var conn = new SqlConnection(_fixture.ConnectionString);
        await conn.OpenAsync();
        var conteos = new Dictionary<string, int>();
        foreach (var tabla in TablasLegadas)
        {
            await using var cmd = new SqlCommand($"SELECT COUNT(*) FROM dbo.{tabla};", conn);
            conteos[tabla] = (int)(await cmd.ExecuteScalarAsync())!;
        }
        return conteos;
    }

    private const string TipoGuarnicion = "507f0241-5b99-11e3-871b-94de8058637a";
    private const string TipoBebida = "dd1391bb-c488-11e2-a2ad-002719b373e4";
    private const string TipoPan = "45ba433e-f259-4a39-95ff-d6eafb313cea";

    private async Task<int> CrearBorradorConRenglonAsync(HttpClient client)
    {
        var resDoc = await client.PostAsJsonAsync("/api/ensambles/pos", new { idBodega = 59 });
        resDoc.EnsureSuccessStatusCode();
        var docJson = await resDoc.Content.ReadFromJsonAsync<JsonElement>();
        var idDoc = docJson.GetProperty("idEnsamblePos").GetInt32();

        var resRenglon = await client.PostAsJsonAsync($"/api/ensambles/pos/{idDoc}/renglones", new
        {
            idPlatillo = 15709,
            cantidad = 2m,
            opciones = new[]
            {
                new { idOpcionTipo = TipoGuarnicion, idArticulo = 6469 },
                new { idOpcionTipo = TipoBebida, idArticulo = 18182 },
                new { idOpcionTipo = TipoPan, idArticulo = 6545 }
            }
        });
        resRenglon.EnsureSuccessStatusCode();

        return idDoc;
    }

    [Fact]
    public async Task Eliminar_UsuarioA_BorradorConRenglon_Devuelve204SinCuerpo_YPersisteDebajaEIdUsuarioBajaMix4_SinAfectarTablasCompartidas()
    {
        var client = CrearCliente(TokenPruebas.GenerarTokenUsuarioA("3096"));
        var idDoc = await CrearBorradorConRenglonAsync(client);

        var conteosAntes = await ObtenerConteosTablasLegadasAsync();

        var response = await client.DeleteAsync($"/api/ensambles/pos/{idDoc}");
        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        var contenido = await response.Content.ReadAsStringAsync();
        contenido.ShouldBeEmpty();

        var conteosDespues = await ObtenerConteosTablasLegadasAsync();
        foreach (var tabla in TablasLegadas)
        {
            conteosDespues[tabla].ShouldBe(conteosAntes[tabla], $"La tabla {tabla} no debió modificarse.");
        }

        // En la base con IgnoreQueryFilters, Debaja es la hora de Guatemala y IdUsuarioBajaMix4 = 3096
        await using var db = CrearDbContext();
        var doc = await db.EnsamblesPos
            .IgnoreQueryFilters()
            .Include(d => d.Renglones)
                .ThenInclude(r => r.Opciones)
            .FirstOrDefaultAsync(d => d.IdEnsamblePos == idDoc);

        doc.ShouldNotBeNull();
        doc.Debaja.ShouldBe(HoraGuatemalaEsperada);
        doc.IdUsuarioBajaMix4.ShouldBe(3096);
        doc.Renglones.Count.ShouldBe(1);
        doc.Renglones[0].Opciones.Count.ShouldBe(3);
        doc.Renglones[0].Opciones.ShouldContain(o => o.IdArticulo == 6469);
    }

    [Fact]
    public async Task Eliminar_TokenSinNameIdentifier_GuardaNullEnIdUsuarioBajaMix4()
    {
        var clientCrear = CrearCliente(TokenPruebas.GenerarTokenUsuarioA("3096"));
        var idDoc = await CrearBorradorConRenglonAsync(clientCrear);

        var clientEliminar = CrearCliente(TokenPruebas.GenerarTokenUsuarioA(null));
        var response = await clientEliminar.DeleteAsync($"/api/ensambles/pos/{idDoc}");
        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);

        await using var db = CrearDbContext();
        var doc = await db.EnsamblesPos
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(d => d.IdEnsamblePos == idDoc);

        doc.ShouldNotBeNull();
        doc.Debaja.ShouldBe(HoraGuatemalaEsperada);
        doc.IdUsuarioBajaMix4.ShouldBeNull();
    }
}
