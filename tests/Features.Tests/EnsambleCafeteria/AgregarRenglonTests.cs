using System.Diagnostics;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Features.Tests.Infraestructura;
using Microsoft.EntityFrameworkCore;
using mix4_product_assembly_service.Infrastructure.Persistence;
using Shouldly;
using Xunit;

namespace Features.Tests.EnsambleCafeteria;

public class AgregarRenglonTests : IClassFixture<BaseDatosFixture>
{
    private readonly BaseDatosFixture _fixture;
    private readonly ApiFactory _factory;

    private const string TipoGuarnicion = "507f0241-5b99-11e3-871b-94de8058637a";
    private const string TipoBebida = "dd1391bb-c488-11e2-a2ad-002719b373e4";
    private const string TipoPan = "45ba433e-f259-4a39-95ff-d6eafb313cea";

    public AgregarRenglonTests(BaseDatosFixture fixture)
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

    private async Task<int> CrearEnsamblePosAsync(HttpClient client, int idBodega)
    {
        var response = await client.PostAsJsonAsync("/api/ensambles/pos", new { idBodega });
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        return body.GetProperty("idEnsamblePos").GetInt32();
    }

    [Fact]
    public async Task Agregar_MismasOpciones_FusionaRenglonesYMantieneId()
    {
        var client = CrearClienteAutenticado(TokenPruebas.GenerarTokenUsuarioA());
        var idDoc = await CrearEnsamblePosAsync(client, 59);

        var opciones = new[]
        {
            new { idOpcionTipo = TipoGuarnicion, idArticulo = 6469 },
            new { idOpcionTipo = TipoBebida, idArticulo = 18182 },
            new { idOpcionTipo = TipoPan, idArticulo = 6545 }
        };

        var res1 = await client.PostAsJsonAsync($"/api/ensambles/pos/{idDoc}/renglones", new
        {
            idPlatillo = 15709,
            cantidad = 3.00000m,
            opciones
        });

        res1.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body1 = await res1.Content.ReadFromJsonAsync<JsonElement>();
        var idRenglon1 = body1.GetProperty("idRenglon").GetInt32();

        var res2 = await client.PostAsJsonAsync($"/api/ensambles/pos/{idDoc}/renglones", new
        {
            idPlatillo = 15709,
            cantidad = 1.00000m,
            opciones
        });

        res2.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body2 = await res2.Content.ReadFromJsonAsync<JsonElement>();
        var idRenglon2 = body2.GetProperty("idRenglon").GetInt32();

        idRenglon2.ShouldBe(idRenglon1);

        await using var db = CrearDbContext();
        var doc = await db.EnsamblesPos.Include(d => d.Renglones).FirstOrDefaultAsync(d => d.IdEnsamblePos == idDoc);
        doc.ShouldNotBeNull();
        doc.Renglones.Count.ShouldBe(1);
        doc.Renglones[0].Cantidad.Valor.ShouldBe(4.00000m);
    }

    [Fact]
    public async Task Agregar_DosOpcionesEnMismoTipo_Devuelve422()
    {
        var client = CrearClienteAutenticado(TokenPruebas.GenerarTokenUsuarioA());
        var idDoc = await CrearEnsamblePosAsync(client, 59);

        var res = await client.PostAsJsonAsync($"/api/ensambles/pos/{idDoc}/renglones", new
        {
            idPlatillo = 15709,
            cantidad = 1m,
            opciones = new[]
            {
                new { idOpcionTipo = TipoBebida, idArticulo = 18182 },
                new { idOpcionTipo = TipoBebida, idArticulo = 6608 }
            }
        });

        res.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
    }

    [Fact]
    public async Task Agregar_OpcionNoConfiguradaParaPlatillo_Devuelve422()
    {
        var client = CrearClienteAutenticado(TokenPruebas.GenerarTokenUsuarioA());
        var idDoc = await CrearEnsamblePosAsync(client, 59);

        var res = await client.PostAsJsonAsync($"/api/ensambles/pos/{idDoc}/renglones", new
        {
            idPlatillo = 15709,
            cantidad = 1m,
            opciones = new[]
            {
                new { idOpcionTipo = TipoGuarnicion, idArticulo = 99999 }
            }
        });

        res.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
    }

    [Fact]
    public async Task Agregar_PlatilloSinFormulaAutorizada_Devuelve422()
    {
        var client = CrearClienteAutenticado(TokenPruebas.GenerarTokenUsuarioA());
        var idDoc = await CrearEnsamblePosAsync(client, 59);

        var res = await client.PostAsJsonAsync($"/api/ensambles/pos/{idDoc}/renglones", new
        {
            idPlatillo = 80600,
            cantidad = 1m,
            opciones = Array.Empty<object>()
        });

        res.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
    }

    [Fact]
    public async Task Agregar_CantidadCero_Devuelve400()
    {
        var client = CrearClienteAutenticado(TokenPruebas.GenerarTokenUsuarioA());
        var idDoc = await CrearEnsamblePosAsync(client, 59);

        var res = await client.PostAsJsonAsync($"/api/ensambles/pos/{idDoc}/renglones", new
        {
            idPlatillo = 15709,
            cantidad = 0m,
            opciones = Array.Empty<object>()
        });

        res.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Agregar_EnsambleDeOtraBodega_Devuelve404()
    {
        var clientB = CrearClienteAutenticado(TokenPruebas.GenerarTokenUsuarioB());
        var idDoc269 = await CrearEnsamblePosAsync(clientB, 269);

        var clientA = CrearClienteAutenticado(TokenPruebas.GenerarTokenUsuarioA());
        var res = await clientA.PostAsJsonAsync($"/api/ensambles/pos/{idDoc269}/renglones", new
        {
            idPlatillo = 15709,
            cantidad = 1m,
            opciones = Array.Empty<object>()
        });

        res.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Agregar_SinToken_Devuelve401()
    {
        var clientA = CrearClienteAutenticado(TokenPruebas.GenerarTokenUsuarioA());
        var idDoc = await CrearEnsamblePosAsync(clientA, 59);

        var anonimo = _factory.CreateClient();
        var res = await anonimo.PostAsJsonAsync($"/api/ensambles/pos/{idDoc}/renglones", new
        {
            idPlatillo = 15709,
            cantidad = 1m,
            opciones = Array.Empty<object>()
        });

        res.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Agregar_EnsamblePosAplicado_Devuelve422()
    {
        var client = CrearClienteAutenticado(TokenPruebas.GenerarTokenUsuarioA());
        var idDoc = await CrearEnsamblePosAsync(client, 59);

        await using (var db = CrearDbContext())
        {
            await db.Database.ExecuteSqlAsync($"UPDATE dbo.Pro_EnsambleCaf SET Estado = 1 WHERE IdDocumento = {idDoc}");
        }

        var res = await client.PostAsJsonAsync($"/api/ensambles/pos/{idDoc}/renglones", new
        {
            idPlatillo = 15709,
            cantidad = 1m,
            opciones = Array.Empty<object>()
        });

        res.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
    }

    [Fact]
    public async Task Agregar_TiempoRespuestaMenorA500Ms()
    {
        var client = CrearClienteAutenticado(TokenPruebas.GenerarTokenUsuarioA());
        var idDoc = await CrearEnsamblePosAsync(client, 59);

        // Warmup request
        await client.PostAsJsonAsync($"/api/ensambles/pos/{idDoc}/renglones", new
        {
            idPlatillo = 15709,
            cantidad = 1m,
            opciones = Array.Empty<object>()
        });

        // Measured request
        var sw = Stopwatch.StartNew();
        var res = await client.PostAsJsonAsync($"/api/ensambles/pos/{idDoc}/renglones", new
        {
            idPlatillo = 15709,
            cantidad = 1m,
            opciones = Array.Empty<object>()
        });
        sw.Stop();

        res.StatusCode.ShouldBe(HttpStatusCode.OK);
        sw.ElapsedMilliseconds.ShouldBeLessThan(500);
    }
}
