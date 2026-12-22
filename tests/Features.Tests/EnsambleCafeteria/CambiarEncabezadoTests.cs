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

public class CambiarEncabezadoTests : IClassFixture<BaseDatosFixture>
{
    private readonly BaseDatosFixture _fixture;
    private readonly ApiFactory _factory;

    public CambiarEncabezadoTests(BaseDatosFixture fixture)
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
    public async Task CambiarEncabezado_Motivo43TextoYDestino70373_Devuelve204YPersiste()
    {
        var client = CrearClienteAutenticado(TokenPruebas.GenerarTokenUsuarioA());
        var idDoc = await CrearEnsamblePosAsync(client, 59);

        var putRes = await client.PutAsJsonAsync($"/api/ensambles/pos/{idDoc}/encabezado", new
        {
            idMotivo = 43,
            observaciones = "Almuerzo personal turno mañana",
            idDestino = 70373
        });

        putRes.StatusCode.ShouldBe(HttpStatusCode.NoContent);

        await using var db = CrearDbContext();
        var doc = await db.EnsamblesPos.FirstOrDefaultAsync(d => d.IdEnsamblePos == idDoc);
        doc.ShouldNotBeNull();
        doc.Motivo.ShouldNotBeNull();
        doc.Motivo.Valor.ShouldBe(MotivoConsumo.ConsumoPersonal);
        doc.Observacion.Texto.ShouldBe("Almuerzo personal turno mañana");
        doc.Destino.ShouldNotBeNull();
        doc.Destino.IdEntidad.ShouldBe(70373);
        doc.ObservacionFinal.ShouldBe("Consumo Personal - Almuerzo personal turno mañana");
    }

    [Fact]
    public async Task CambiarEncabezado_DestinoIgualABodegaOrigen_Devuelve422()
    {
        var client = CrearClienteAutenticado(TokenPruebas.GenerarTokenUsuarioA());
        var idDoc = await CrearEnsamblePosAsync(client, 59);

        var putRes = await client.PutAsJsonAsync($"/api/ensambles/pos/{idDoc}/encabezado", new
        {
            idDestino = 59
        });

        putRes.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
    }

    [Fact]
    public async Task CambiarEncabezado_DestinoTipo20_Devuelve422()
    {
        var client = CrearClienteAutenticado(TokenPruebas.GenerarTokenUsuarioA());
        var idDoc = await CrearEnsamblePosAsync(client, 59);

        var putRes = await client.PutAsJsonAsync($"/api/ensambles/pos/{idDoc}/encabezado", new
        {
            idDestino = 99920
        });

        putRes.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
    }

    [Fact]
    public async Task CambiarEncabezado_DestinoDadoDeBaja_Devuelve422()
    {
        var client = CrearClienteAutenticado(TokenPruebas.GenerarTokenUsuarioA());
        var idDoc = await CrearEnsamblePosAsync(client, 59);

        var putRes = await client.PutAsJsonAsync($"/api/ensambles/pos/{idDoc}/encabezado", new
        {
            idDestino = 60
        });

        putRes.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
    }

    [Fact]
    public async Task CambiarEncabezado_EnsambleDeOtraBodega_Devuelve404()
    {
        var clientB = CrearClienteAutenticado(TokenPruebas.GenerarTokenUsuarioB());
        var idDoc269 = await CrearEnsamblePosAsync(clientB, 269);

        var clientA = CrearClienteAutenticado(TokenPruebas.GenerarTokenUsuarioA());
        var putRes = await clientA.PutAsJsonAsync($"/api/ensambles/pos/{idDoc269}/encabezado", new
        {
            idMotivo = 43
        });

        putRes.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task CambiarEncabezado_SinToken_Devuelve401()
    {
        var clientA = CrearClienteAutenticado(TokenPruebas.GenerarTokenUsuarioA());
        var idDoc = await CrearEnsamblePosAsync(clientA, 59);

        var clientAnonimo = _factory.CreateClient();
        var putRes = await clientAnonimo.PutAsJsonAsync($"/api/ensambles/pos/{idDoc}/encabezado", new
        {
            idMotivo = 43
        });

        putRes.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task CambiarEncabezado_EnsamblePosAplicado_Devuelve422()
    {
        var client = CrearClienteAutenticado(TokenPruebas.GenerarTokenUsuarioA());
        var idDoc = await CrearEnsamblePosAsync(client, 59);

        // Modificar estado del ensamble a Aplicado (1) directamente en BD
        await using (var db = CrearDbContext())
        {
            await db.Database.ExecuteSqlAsync($"UPDATE dbo.Pro_EnsambleCaf SET Estado = 1 WHERE IdDocumento = {idDoc}");
        }

        var putRes = await client.PutAsJsonAsync($"/api/ensambles/pos/{idDoc}/encabezado", new
        {
            idMotivo = 43
        });

        putRes.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
    }

    private static Dictionary<string, string?> ConfiguracionDestinos(int[] tipos, int[] entidades)
    {
        var valores = new Dictionary<string, string?>
        {
            ["Origen:TiposEntidad:0"] = "5",
            ["Destinos:TiposEntidad"] = tipos.Length == 0 ? "" : null,
            ["Destinos:Entidades"] = entidades.Length == 0 ? "" : null
        };
        for (var i = 0; i < tipos.Length; i++) valores[$"Destinos:TiposEntidad:{i}"] = tipos[i].ToString();
        for (var i = 0; i < entidades.Length; i++) valores[$"Destinos:Entidades:{i}"] = entidades[i].ToString();
        return valores;
    }

    private async Task SembrarDestinosDeListaAsync()
    {
        await using var db = CrearDbContext();
        await db.Database.ExecuteSqlAsync($"""
            IF NOT EXISTS (SELECT 1 FROM dbo.Gen_Entidad WHERE IdEntidad = 179)
                INSERT INTO dbo.Gen_Entidad (IdEntidad, Codigo, Nombre, IdTipoEntidad, IdEmpresa, IdTipoBodega, Debaja)
                VALUES (179, 'ENT179', 'Entidad 179', 8, 1, NULL, NULL),
                       (178, 'ENT178', 'Entidad 178 de baja', 8, 1, NULL, '2023-11-07 10:43:45'),
                       (177, 'ENT177', 'Entidad 177 fuera de la lista', 8, 1, NULL, NULL)
            """);
    }

    private async Task<HttpStatusCode> CambiarDestinoAsync(Dictionary<string, string?> configuracion, int idDestino)
    {
        await SembrarDestinosDeListaAsync();
        using var factory = new ApiFactory(_fixture, configuracion);
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TokenPruebas.GenerarTokenUsuarioA());
        var idDoc = await CrearEnsamblePosAsync(client, 59);

        var respuesta = await client.PutAsJsonAsync($"/api/ensambles/pos/{idDoc}/encabezado", new { idDestino });
        return respuesta.StatusCode;
    }

    [Fact]
    public async Task CambiarEncabezado_DestinoDeLaListaDeEntidades_SeAcepta() =>
        (await CambiarDestinoAsync(ConfiguracionDestinos([], [179]), 179)).ShouldBe(HttpStatusCode.NoContent);

    [Fact]
    public async Task CambiarEncabezado_DestinoDeUnTipoPermitido_SeAcepta() =>
        (await CambiarDestinoAsync(ConfiguracionDestinos([13], []), 70373)).ShouldBe(HttpStatusCode.NoContent);

    private async Task<HttpStatusCode> CambiarMotivoAsync(int idMotivo, params int[] motivosPermitidos)
    {
        var configuracion = new Dictionary<string, string?> { ["Origen:TiposEntidad:0"] = "4", ["Origen:TiposEntidad:1"] = "5" };
        for (var i = 0; i < motivosPermitidos.Length; i++) configuracion[$"Motivos:Ids:{i}"] = motivosPermitidos[i].ToString();

        using var factory = motivosPermitidos.Length == 0 ? new ApiFactory(_fixture) : new ApiFactory(_fixture, configuracion);
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TokenPruebas.GenerarTokenUsuarioA());
        var idDoc = await CrearEnsamblePosAsync(client, 59);

        var respuesta = await client.PutAsJsonAsync($"/api/ensambles/pos/{idDoc}/encabezado", new { idMotivo });
        if (respuesta.StatusCode == HttpStatusCode.NoContent)
        {
            await using var db = CrearDbContext();
            var doc = await db.EnsamblesPos.AsNoTracking().FirstAsync(d => d.IdEnsamblePos == idDoc);
            doc.Motivo!.Id.ShouldBe(idMotivo);
        }
        return respuesta.StatusCode;
    }

    [Theory]
    [InlineData(1116)]
    [InlineData(16)]
    [InlineData(1129)]
    [InlineData(46)]
    [InlineData(43)]
    public async Task CambiarEncabezado_MotivoDeLaLista_SeAceptaYSePersiste(int idMotivo) =>
        (await CambiarMotivoAsync(idMotivo)).ShouldBe(HttpStatusCode.NoContent);

    [Theory]
    [InlineData(44)]      // existe pero está de baja y no está en la lista
    [InlineData(999999)]  // no existe
    public async Task CambiarEncabezado_MotivoFueraDeLaLista_Devuelve422(int idMotivo) =>
        (await CambiarMotivoAsync(idMotivo)).ShouldBe(HttpStatusCode.UnprocessableEntity);

    [Fact]
    public async Task CambiarEncabezado_MotivoRetiradoDeLaConfiguracion_Devuelve422() =>
        (await CambiarMotivoAsync(43, 46)).ShouldBe(HttpStatusCode.UnprocessableEntity);

    [Fact]
    public async Task CambiarEncabezado_MotivoEnLaListaPeroInexistente_Devuelve422() =>
        (await CambiarMotivoAsync(999999, 999999)).ShouldBe(HttpStatusCode.UnprocessableEntity);

    [Theory]
    [InlineData(177)]   // existe pero no está en la lista ni su tipo está permitido
    [InlineData(178)]   // en la lista pero dada de baja
    [InlineData(59)]    // en la lista pero es la bodega de origen
    [InlineData(999999)] // no existe
    public async Task CambiarEncabezado_DestinoNoValido_Devuelve422(int idDestino) =>
        (await CambiarDestinoAsync(ConfiguracionDestinos([], [179, 178, 59, 999999]), idDestino))
            .ShouldBe(HttpStatusCode.UnprocessableEntity);

    [Fact]
    public async Task CambiarEncabezado_MotivoPermitidoYNoPermitidoParaDestino_Responde204y422()
    {
        var configuracion = new Dictionary<string, string?>
        {
            ["Origen:TiposEntidad:0"] = "4",
            ["Origen:TiposEntidad:1"] = "5",
            ["Destinos:179:0"] = "46",
        };
        using var factory = new ApiFactory(_fixture, configuracion);
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TokenPruebas.GenerarTokenUsuarioA());
        var idDoc = await CrearEnsamblePosAsync(client, 59);

        var invalido = await client.PutAsJsonAsync($"/api/ensambles/pos/{idDoc}/encabezado", new { idDestino = 179, idMotivo = 43 });
        invalido.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);

        var valido = await client.PutAsJsonAsync($"/api/ensambles/pos/{idDoc}/encabezado", new { idDestino = 179, idMotivo = 46 });
        valido.StatusCode.ShouldBe(HttpStatusCode.NoContent);
    }
}
