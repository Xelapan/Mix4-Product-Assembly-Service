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

public class EditarRenglonTests : IClassFixture<BaseDatosFixture>
{
    private readonly BaseDatosFixture _fixture;
    private readonly ApiFactory _factory;

    private const string TipoGuarnicion = "507f0241-5b99-11e3-871b-94de8058637a";
    private const string TipoBebida = "dd1391bb-c488-11e2-a2ad-002719b373e4";
    private const string TipoPan = "45ba433e-f259-4a39-95ff-d6eafb313cea";

    public EditarRenglonTests(BaseDatosFixture fixture)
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

    private async Task<int> AgregarRenglonAsync(HttpClient client, int idDoc, int idPlatillo, decimal cantidad, object[] opciones)
    {
        var response = await client.PostAsJsonAsync($"/api/ensambles/pos/{idDoc}/renglones", new
        {
            idPlatillo,
            cantidad,
            opciones
        });
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        return body.GetProperty("idRenglon").GetInt32();
    }

    [Fact]
    public async Task Editar_CambiarCantidadYOpciones_Devuelve200YActualiza()
    {
        var client = CrearClienteAutenticado(TokenPruebas.GenerarTokenUsuarioA());
        var idDoc = await CrearEnsamblePosAsync(client, 59);

        var idRenglon = await AgregarRenglonAsync(client, idDoc, 15709, 2m, [
            new { idOpcionTipo = TipoGuarnicion, idArticulo = 6469 }
        ]);

        var res = await client.PutAsJsonAsync($"/api/ensambles/pos/{idDoc}/renglones/{idRenglon}", new
        {
            idPlatillo = 15709,
            cantidad = 5m,
            opciones = new[]
            {
                new { idOpcionTipo = TipoBebida, idArticulo = 18182 }
            }
        });

        res.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await res.Content.ReadFromJsonAsync<JsonElement>();
        body.GetProperty("idRenglon").GetInt32().ShouldBe(idRenglon);

        await using var db = CrearDbContext();
        var doc = await db.EnsamblesPos.Include(d => d.Renglones).ThenInclude(r => r.Opciones).FirstOrDefaultAsync(d => d.IdEnsamblePos == idDoc);
        doc.ShouldNotBeNull();
        doc.Renglones.Count.ShouldBe(1);
        doc.Renglones[0].Cantidad.Valor.ShouldBe(5m);
        doc.Renglones[0].Opciones.Count.ShouldBe(1);
        doc.Renglones[0].Opciones[0].IdArticulo.ShouldBe(18182);
    }

    [Fact]
    public async Task Editar_HastaQuedarIgualAOtro_SeFusionan()
    {
        var client = CrearClienteAutenticado(TokenPruebas.GenerarTokenUsuarioA());
        var idDoc = await CrearEnsamblePosAsync(client, 59);

        var r1 = await AgregarRenglonAsync(client, idDoc, 15709, 2m, [
            new { idOpcionTipo = TipoGuarnicion, idArticulo = 6469 }
        ]);

        var r2 = await AgregarRenglonAsync(client, idDoc, 15709, 3m, [
            new { idOpcionTipo = TipoBebida, idArticulo = 18182 }
        ]);

        var res = await client.PutAsJsonAsync($"/api/ensambles/pos/{idDoc}/renglones/{r2}", new
        {
            idPlatillo = 15709,
            cantidad = 3m,
            opciones = new[]
            {
                new { idOpcionTipo = TipoGuarnicion, idArticulo = 6469 }
            }
        });

        res.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await res.Content.ReadFromJsonAsync<JsonElement>();
        var idSobreviviente = body.GetProperty("idRenglon").GetInt32();
        idSobreviviente.ShouldBe(r1);

        await using var db = CrearDbContext();
        var doc = await db.EnsamblesPos.Include(d => d.Renglones).FirstOrDefaultAsync(d => d.IdEnsamblePos == idDoc);
        doc.ShouldNotBeNull();
        doc.Renglones.Count.ShouldBe(1);
        doc.Renglones[0].IdRenglon.ShouldBe(r1);
        doc.Renglones[0].Cantidad.Valor.ShouldBe(5m);
    }

    [Fact]
    public async Task Editar_SeleccionandoOpcionDadaDeBaja_Devuelve422YRenglonPermaneceIntacto()
    {
        var client = CrearClienteAutenticado(TokenPruebas.GenerarTokenUsuarioA());
        var idDoc = await CrearEnsamblePosAsync(client, 59);

        var idRenglon = await AgregarRenglonAsync(client, idDoc, 15709, 2m, [
            new { idOpcionTipo = TipoGuarnicion, idArticulo = 6469 }
        ]);

        // Dar de baja la opción 6608 en Pos_Opcion
        await using (var db = CrearDbContext())
        {
            await db.Database.ExecuteSqlAsync($"UPDATE dbo.Pos_Opcion SET Debaja = GETDATE() WHERE IdArticulo = '87e50a11-4a5e-11e4-aca1-5cd998f62b11'");
        }

        var res = await client.PutAsJsonAsync($"/api/ensambles/pos/{idDoc}/renglones/{idRenglon}", new
        {
            idPlatillo = 15709,
            cantidad = 2m,
            opciones = new[]
            {
                new { idOpcionTipo = TipoBebida, idArticulo = 6608 }
            }
        });

        res.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);

        // Restaurar estado de opción en BD para no afectar otras pruebas
        await using (var db = CrearDbContext())
        {
            await db.Database.ExecuteSqlAsync($"UPDATE dbo.Pos_Opcion SET Debaja = NULL WHERE IdArticulo = '87e50a11-4a5e-11e4-aca1-5cd998f62b11'");
        }

        await using (var db = CrearDbContext())
        {
            var doc = await db.EnsamblesPos.Include(d => d.Renglones).ThenInclude(r => r.Opciones).FirstOrDefaultAsync(d => d.IdEnsamblePos == idDoc);
            doc.ShouldNotBeNull();
            doc.Renglones.Count.ShouldBe(1);
            doc.Renglones[0].Opciones[0].IdArticulo.ShouldBe(6469);
        }
    }

    [Fact]
    public async Task Editar_RenglonInexistente_Devuelve422()
    {
        var client = CrearClienteAutenticado(TokenPruebas.GenerarTokenUsuarioA());
        var idDoc = await CrearEnsamblePosAsync(client, 59);

        var res = await client.PutAsJsonAsync($"/api/ensambles/pos/{idDoc}/renglones/99999", new
        {
            idPlatillo = 15709,
            cantidad = 1m,
            opciones = Array.Empty<object>()
        });

        res.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
    }

    [Fact]
    public async Task Editar_EnsambleDeOtraBodega_Devuelve404()
    {
        var clientB = CrearClienteAutenticado(TokenPruebas.GenerarTokenUsuarioB());
        var idDoc269 = await CrearEnsamblePosAsync(clientB, 269);
        var idRenglon = await AgregarRenglonAsync(clientB, idDoc269, 15709, 1m, []);

        var clientA = CrearClienteAutenticado(TokenPruebas.GenerarTokenUsuarioA());
        var res = await clientA.PutAsJsonAsync($"/api/ensambles/pos/{idDoc269}/renglones/{idRenglon}", new
        {
            idPlatillo = 15709,
            cantidad = 2m,
            opciones = Array.Empty<object>()
        });

        res.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Editar_SinToken_Devuelve401()
    {
        var clientA = CrearClienteAutenticado(TokenPruebas.GenerarTokenUsuarioA());
        var idDoc = await CrearEnsamblePosAsync(clientA, 59);
        var idRenglon = await AgregarRenglonAsync(clientA, idDoc, 15709, 1m, []);

        var anonimo = _factory.CreateClient();
        var res = await anonimo.PutAsJsonAsync($"/api/ensambles/pos/{idDoc}/renglones/{idRenglon}", new
        {
            idPlatillo = 15709,
            cantidad = 2m,
            opciones = Array.Empty<object>()
        });

        res.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Editar_EnsamblePosAplicado_Devuelve422()
    {
        var client = CrearClienteAutenticado(TokenPruebas.GenerarTokenUsuarioA());
        var idDoc = await CrearEnsamblePosAsync(client, 59);
        var idRenglon = await AgregarRenglonAsync(client, idDoc, 15709, 1m, []);

        await using (var db = CrearDbContext())
        {
            await db.Database.ExecuteSqlAsync($"UPDATE dbo.Pro_EnsambleCaf SET Estado = 1 WHERE IdDocumento = {idDoc}");
        }

        var res = await client.PutAsJsonAsync($"/api/ensambles/pos/{idDoc}/renglones/{idRenglon}", new
        {
            idPlatillo = 15709,
            cantidad = 2m,
            opciones = Array.Empty<object>()
        });

        res.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
    }
}
