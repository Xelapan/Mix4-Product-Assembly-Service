using Features.Tests.Infraestructura;
using Microsoft.EntityFrameworkCore;
using mix4_product_assembly_service.Domain.Puertos;
using mix4_product_assembly_service.Infrastructure.Persistence;
using Shouldly;
using Xunit;

namespace Features.Tests.Persistence;

public class ConfiguracionOpcionesTests : IClassFixture<BaseDatosFixture>
{
    private readonly BaseDatosFixture _fixture;

    public ConfiguracionOpcionesTests(BaseDatosFixture fixture)
    {
        _fixture = fixture;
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
    public async Task ObtenerAsync_Pollo15709_Devuelve3TiposConOpcionesYFormulaAutorizada()
    {
        await using var db = CrearDbContext();
        IConfiguracionOpciones servicio = new ConfiguracionOpciones(db);

        var config = await servicio.ObtenerAsync(15709);

        config.IdPlatillo.ShouldBe(15709);
        config.TieneFormulaAutorizada.ShouldBeTrue();
        config.EsPlatoFuerte.ShouldBeTrue();

        // 3 tipos configurados en la semilla: Guarnicion 1, Bebida, 16 Pan con/sin mantequilla
        config.OpcionesPorTipo.Count.ShouldBe(3);

        // Validar que permite opciones
        config.PermiteOpcion("507f0241-5b99-11e3-871b-94de8058637a", 6469).ShouldBeTrue(); // Guarnicion 1: Ensalada mixta
        config.PermiteOpcion("dd1391bb-c488-11e2-a2ad-002719b373e4", 18182).ShouldBeTrue(); // Bebida: Limonada cardamomo
        config.PermiteOpcion("45ba433e-f259-4a39-95ff-d6eafb313cea", 6545).ShouldBeTrue(); // Pan: Pan con ajo
    }

    [Fact]
    public async Task ObtenerAsync_CordonBleu6508_Devuelve6TiposConOpciones()
    {
        await using var db = CrearDbContext();
        IConfiguracionOpciones servicio = new ConfiguracionOpciones(db);

        var config = await servicio.ObtenerAsync(6508);

        config.IdPlatillo.ShouldBe(6508);
        config.TieneFormulaAutorizada.ShouldBeTrue();
        config.EsPlatoFuerte.ShouldBeTrue();

        // 6 tipos configurados en la semilla: Guarnicion 1, Guarnicion 2, Bebida, 16 Pan, Pan, Sopa
        config.OpcionesPorTipo.Count.ShouldBe(6);
    }

    [Fact]
    public async Task ObtenerAsync_PlatilloSinFormula80600_TieneFormulaAutorizadaFalse()
    {
        await using var db = CrearDbContext();
        IConfiguracionOpciones servicio = new ConfiguracionOpciones(db);

        var config = await servicio.ObtenerAsync(80600);

        config.IdPlatillo.ShouldBe(80600);
        config.TieneFormulaAutorizada.ShouldBeFalse();
        config.EsPlatoFuerte.ShouldBeFalse();
    }
}
