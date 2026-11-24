using Features.Tests.Infraestructura;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using mix4_product_assembly_service.Common.Security;
using mix4_product_assembly_service.Infrastructure.Persistence;
using Shouldly;
using Xunit;

namespace Features.Tests.Seguridad;

public class OrigenPorDefectoTests(BaseDatosFixture fixture) : IClassFixture<BaseDatosFixture>, IAsyncLifetime
{
    private const int IdTienda = 99904;
    private const int IdCafeteria = 59;
    private const int IdTurno = 99931;
    private const int IdPuntoCaliente = 99932;
    private const int IdPuntoFrio = 99933;

    private static IConfiguration ConfiguracionSinTiposDeOrigen() => new ConfigurationBuilder()
        .AddInMemoryCollection(new Dictionary<string, string?> { ["Mix3:IdEmpresa"] = "1" })
        .Build();

    private static IConfiguration ConfiguracionConTiposDeOrigen(params int[] tipos) => new ConfigurationBuilder()
        .AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Mix3:IdEmpresa"] = "1",
            ["Origen:TiposEntidad:0"] = tipos[0].ToString(),
            ["Origen:TiposEntidad:1"] = tipos[1].ToString()
        })
        .Build();

    private EnsambleCafDbContext CrearDbContext()
    {
        var options = new DbContextOptionsBuilder<EnsambleCafDbContext>()
            .UseSqlServer(fixture.ConnectionString, o =>
            {
                o.UseCompatibilityLevel(130);
                o.MigrationsHistoryTable("__EFMigrationsHistory_EnsambleCaf");
            })
            .Options;
        return new EnsambleCafDbContext(options);
    }

    private sealed class UsuarioSinBodegas : IUsuarioActual
    {
        public string IdUsuarioMix3 => TokenPruebas.UsuarioSinBodegasId;
        public string Nombre => "Usuario Sin Bodegas";
    }

    public async Task InitializeAsync()
    {
        await using var db = CrearDbContext();
        await db.Database.ExecuteSqlAsync($"""
            IF NOT EXISTS (SELECT 1 FROM dbo.Gen_Entidad WHERE IdEntidad = {IdTienda})
                INSERT INTO dbo.Gen_Entidad (IdEntidad, Codigo, Nombre, IdTipoEntidad, IdEmpresa, IdTipoBodega, Debaja)
                VALUES ({IdTienda}, 'TND', 'Tienda de prueba', 4, 1, NULL, NULL)
            """);
        await db.Database.ExecuteSqlAsync($"""
            IF NOT EXISTS (SELECT 1 FROM dbo.Gen_Entidad WHERE IdEntidad = {IdTurno})
                INSERT INTO dbo.Gen_Entidad (IdEntidad, Codigo, Nombre, IdTipoEntidad, IdEmpresa, IdTipoBodega, Debaja)
                VALUES ({IdTurno}, 'TUR', 'Turno de prueba', 3, 1, NULL, NULL),
                       ({IdPuntoCaliente}, 'PCA', 'Punto caliente de prueba', 6, 1, NULL, NULL),
                       ({IdPuntoFrio}, 'PFR', 'Punto frio de prueba', 7, 1, NULL, NULL)
            """);
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task ObtenerBodegasPermitidasAsync_SinClaveOrigenTiposEntidad_SoloCafeterias()
    {
        await using var db = CrearDbContext();
        var auth = new AutorizacionCafeteria(db, new UsuarioSinBodegas(), ConfiguracionSinTiposDeOrigen());

        var permitidas = await auth.ObtenerBodegasPermitidasAsync();

        permitidas.ShouldContain(IdCafeteria);
        permitidas.ShouldNotContain(IdTienda);
    }

    [Fact]
    public async Task ObtenerBodegasPermitidasAsync_SinClaveOrigenTiposEntidad_IncluyeTipos5_3_6Y7_ExcluyeTipo4()
    {
        await using var db = CrearDbContext();
        var auth = new AutorizacionCafeteria(db, new UsuarioSinBodegas(), ConfiguracionSinTiposDeOrigen());

        var permitidas = await auth.ObtenerBodegasPermitidasAsync();

        permitidas.ShouldContain(IdCafeteria);
        permitidas.ShouldContain(IdTurno);
        permitidas.ShouldContain(IdPuntoCaliente);
        permitidas.ShouldContain(IdPuntoFrio);
        permitidas.ShouldNotContain(IdTienda);
    }

    [Fact]
    public async Task ObtenerBodegasPermitidasAsync_ConTipos4Y5Configurados_IncluyeTienda()
    {
        await using var db = CrearDbContext();
        var auth = new AutorizacionCafeteria(db, new UsuarioSinBodegas(), ConfiguracionConTiposDeOrigen(4, 5));

        var permitidas = await auth.ObtenerBodegasPermitidasAsync();

        permitidas.ShouldContain(IdCafeteria);
        permitidas.ShouldContain(IdTienda);
    }
}
