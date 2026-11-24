using Features.Tests.Infraestructura;
using Microsoft.EntityFrameworkCore;
using mix4_product_assembly_service.Infrastructure.Persistence;
using Shouldly;
using Xunit;

namespace Features.Tests.Persistence;

public class UnidadesArticuloTests : IClassFixture<BaseDatosFixture>
{
    private readonly BaseDatosFixture _fixture;

    public UnidadesArticuloTests(BaseDatosFixture fixture)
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
    public async Task NombresAsync_ListaVacia_DevuelveDiccionarioVacio()
    {
        await using var db = CrearDbContext();

        var resultado = await UnidadesArticulo.NombresAsync(db, []);

        resultado.ShouldNotBeNull();
        resultado.ShouldBeEmpty();
    }

    [Fact]
    public async Task NombresAsync_ArticulosSembrados_DevuelveUnidadTipo1YOmiteTipo2()
    {
        await using var db = CrearDbContext();

        // 14492 (lechuga) tiene tipo 1 (libra) y tipo 2 (onza).
        // 19690 (pechuga: libra), 6374 (pan: unidad), 635 (aceite: galón), 80409 (crema: litro).
        int[] ids = [14492, 19690, 6374, 635, 80409];

        var resultado = await UnidadesArticulo.NombresAsync(db, ids);

        resultado[14492].ShouldBe("libra");
        resultado[19690].ShouldBe("libra");
        resultado[6374].ShouldBe("unidad");
        resultado[635].ShouldBe("galón");
        resultado[80409].ShouldBe("litro");
    }

    [Fact]
    public async Task NombresAsync_ArticuloSinTipo1_NoApareceEnDiccionario()
    {
        await using var db = CrearDbContext();

        // 80414 (cilantro) se sembró deliberadamente sin fila tipo 1.
        int[] ids = [80414];

        var resultado = await UnidadesArticulo.NombresAsync(db, ids);

        resultado.ContainsKey(80414).ShouldBeFalse();
    }
}
