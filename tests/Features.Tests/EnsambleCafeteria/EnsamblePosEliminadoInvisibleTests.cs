using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Features.Tests.Infraestructura;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using mix4_product_assembly_service.Infrastructure.Persistence;
using Shouldly;
using Xunit;

namespace Features.Tests.EnsambleCafeteria;

[Collection("Eliminar")]
public class EnsamblePosEliminadoInvisibleTests : IAsyncLifetime
{
    private readonly BaseDatos004Fixture _fixture;
    private readonly ApiFactoryAplicar _factory;

    private const string TipoGuarnicion = "507f0241-5b99-11e3-871b-94de8058637a";
    private const string TipoBebida = "dd1391bb-c488-11e2-a2ad-002719b373e4";
    private const string TipoPan = "45ba433e-f259-4a39-95ff-d6eafb313cea";

    public EnsamblePosEliminadoInvisibleTests(BaseDatos004Fixture fixture)
    {
        _fixture = fixture;
        _factory = new ApiFactoryAplicar(fixture);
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

    [Fact]
    public async Task EnsambleEliminado_Responde404EnTodasLasRutas_NoApareceEnListado_YNoModificaTablasCompartidas()
    {
        var token = TokenPruebas.GenerarTokenUsuarioA("3096");
        var client = CrearCliente(token);

        var resDoc = await client.PostAsJsonAsync("/api/ensambles/pos", new { idBodega = 59 });
        resDoc.EnsureSuccessStatusCode();
        var idDoc = (await resDoc.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("idEnsamblePos").GetInt32();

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
        var idRenglon = (await resRenglon.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("idRenglon").GetInt32();

        var hoy = DateTime.UtcNow.ToString("yyyy-MM-dd");
        var resListadoAntes = await client.GetAsync($"/api/ensambles/pos?fechaInicio={hoy}&fechaFin={hoy}");
        resListadoAntes.EnsureSuccessStatusCode();
        var jsonAntes = await resListadoAntes.Content.ReadFromJsonAsync<JsonElement>();
        var totalAntes = jsonAntes.GetProperty("total").GetInt32();

        var resEliminar = await client.DeleteAsync($"/api/ensambles/pos/{idDoc}");
        resEliminar.StatusCode.ShouldBe(HttpStatusCode.NoContent);

        await using var db = CrearDbContext();
        var docBaja = await db.EnsamblesPos.IgnoreQueryFilters().FirstAsync(d => d.IdEnsamblePos == idDoc);
        var debajaEsperada = docBaja.Debaja;
        debajaEsperada.ShouldNotBeNull();

        var conteosBase = await ObtenerConteosTablasLegadasAsync();

        var r1 = await client.GetAsync($"/api/ensambles/pos/{idDoc}");
        r1.StatusCode.ShouldBe(HttpStatusCode.NotFound);

        var r2 = await client.GetAsync($"/api/ensambles/pos/{idDoc}/materias-primas");
        r2.StatusCode.ShouldBe(HttpStatusCode.NotFound);

        var r3 = await client.PutAsJsonAsync($"/api/ensambles/pos/{idDoc}/encabezado", new
        {
            idMotivo = 43,
            observaciones = "Prueba encabezado",
            idDestino = 70373
        });
        r3.StatusCode.ShouldBe(HttpStatusCode.NotFound);

        var r4 = await client.PostAsJsonAsync($"/api/ensambles/pos/{idDoc}/renglones", new
        {
            idPlatillo = 15709,
            cantidad = 1m,
            opciones = new[]
            {
                new { idOpcionTipo = TipoGuarnicion, idArticulo = 6469 },
                new { idOpcionTipo = TipoBebida, idArticulo = 18182 },
                new { idOpcionTipo = TipoPan, idArticulo = 6545 }
            }
        });
        r4.StatusCode.ShouldBe(HttpStatusCode.NotFound);

        var r5 = await client.PutAsJsonAsync($"/api/ensambles/pos/{idDoc}/renglones/{idRenglon}", new
        {
            idPlatillo = 15709,
            cantidad = 3m,
            opciones = new[]
            {
                new { idOpcionTipo = TipoGuarnicion, idArticulo = 6469 },
                new { idOpcionTipo = TipoBebida, idArticulo = 18182 },
                new { idOpcionTipo = TipoPan, idArticulo = 6545 }
            }
        });
        r5.StatusCode.ShouldBe(HttpStatusCode.NotFound);

        var r6 = await client.DeleteAsync($"/api/ensambles/pos/{idDoc}/renglones/{idRenglon}");
        r6.StatusCode.ShouldBe(HttpStatusCode.NotFound);

        var r7 = await client.PostAsJsonAsync($"/api/ensambles/pos/{idDoc}/vista-previa", new
        {
            idPlatillo = 15709,
            cantidad = 1m,
            opciones = new[]
            {
                new { idOpcionTipo = TipoGuarnicion, idArticulo = 6469 }
            }
        });
        r7.StatusCode.ShouldBe(HttpStatusCode.NotFound);

        var r8 = await client.AplicarAsync(idDoc);
        r8.StatusCode.ShouldBe(HttpStatusCode.NotFound);

        await using var dbVerif = CrearDbContext();
        var docVerif = await dbVerif.EnsamblesPos.IgnoreQueryFilters().FirstAsync(d => d.IdEnsamblePos == idDoc);
        docVerif.Debaja.ShouldBe(debajaEsperada);

        var conteosFinales = await ObtenerConteosTablasLegadasAsync();
        foreach (var tabla in TablasLegadas)
        {
            conteosFinales[tabla].ShouldBe(conteosBase[tabla]);
        }

        var resListadoDespues = await client.GetAsync($"/api/ensambles/pos?fechaInicio={hoy}&fechaFin={hoy}");
        resListadoDespues.EnsureSuccessStatusCode();
        var jsonDespues = await resListadoDespues.Content.ReadFromJsonAsync<JsonElement>();
        var totalDespues = jsonDespues.GetProperty("total").GetInt32();
        totalDespues.ShouldBe(totalAntes - 1);

        var elementos = jsonDespues.GetProperty("elementos").EnumerateArray();
        elementos.Any(i => i.GetProperty("idEnsamblePos").GetInt32() == idDoc).ShouldBeFalse();
    }
}
