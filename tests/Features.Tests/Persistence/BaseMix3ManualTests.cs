using Microsoft.EntityFrameworkCore;
using mix4_product_assembly_service.Domain.Comun;
using mix4_product_assembly_service.Infrastructure.Persistence;
using Shouldly;

namespace Features.Tests.Persistence;

/// <summary>
/// Verifica la FORMA de <c>Pro_ObtenerFormulacion</c> y de los modelos de lectura contra el esquema real:
/// nombres y tipos de columnas, no montos. Requiere la variable de entorno
/// <c>MIX_LECTURA_CONNECTION</c> (nunca se escribe la cadena en archivos). No corre en CI:
/// <c>dotnet test --filter "Category!=Manual"</c>. Ejecución manual:
/// <c>dotnet test tests/Features.Tests --filter "Category=Manual"</c> contra MIXJulio.
/// </summary>
[Trait("Category", "Manual")]
public class BaseMix3ManualTests : IDisposable
{
    private const string Variable = "MIX_LECTURA_CONNECTION";
    private const int Chuleta = 25523, AceiteGirasol = 635, Batch01 = 1578, TomateRojo = 451, Esperanza = 59;

    /// <summary>Ids de las 14 materias primas del ensamble 1052.</summary>
    private static readonly int[] MateriasPrimas1052 =
        [19690, 460, 25461, 18130, 14492, 6374, 451, 1855, 1852, 620, 635, 2106, 412, 407];

    /// <summary>Ids de los 10 artículos del ensamble 1052.</summary>
    private static readonly int[] Articulos1052 =
        [15709, 25523, 6469, 6540, 18182, 6545, 6608, 27738, 18817, 27739];

    private readonly EnsambleCafDbContext _db;

    public BaseMix3ManualTests()
    {
        var cadena = Environment.GetEnvironmentVariable(Variable);
        if (string.IsNullOrWhiteSpace(cadena))
            throw new InvalidOperationException(
                $"Falta la variable de entorno {Variable} con la cadena de conexión a MIXJulio. " +
                "Defínala en la sesión antes de ejecutar: dotnet test tests/Features.Tests --filter \"Category=Manual\".");

        var opciones = new DbContextOptionsBuilder<EnsambleCafDbContext>()
            .UseSqlServer(cadena, o => o.UseCompatibilityLevel(130))
            .Options;
        _db = new EnsambleCafDbContext(opciones);
    }

    public void Dispose() => _db.Dispose();

    [Fact]
    public async Task Chuleta_x2_tiene_una_formula_y_el_SP_se_mapea_con_las_columnas_reales()
    {
        var formulacion = await new Formulaciones(_db)
            .ObtenerAsync(Chuleta, new Cantidad(2.00000m), CancellationToken.None);

        formulacion.FormulasAutorizadas.ShouldBe(1);
        formulacion.Insumos.ShouldNotBeEmpty();
        formulacion.Insumos.ShouldAllBe(i => !string.IsNullOrWhiteSpace(i.Nombre));

        // CantidadMP cruda 0.004976 → Insumo.Cantidad 0.00498 (redondeo en el dominio, no en la consulta).
        formulacion.Insumos.Single(i => i.IdArticulo == AceiteGirasol).Cantidad.Valor.ShouldBe(0.00498m);

        // 01BATCH no controla existencias (ControlExistencias bit = 0).
        formulacion.Insumos.Single(i => i.IdArticulo == Batch01).ControlExistencias.ShouldBe(false);
    }

    /// <summary>
    /// Diagnóstico del parámetro decimal de <c>FromSql</c>: una cantidad con 5 decimales no debe truncarse a
    /// 2 decimales (escala por defecto de decimal en EF). La fórmula escala linealmente con la cantidad.
    /// </summary>
    [Fact]
    public async Task Cantidad_con_cinco_decimales_llega_completa_al_SP()
    {
        var adaptador = new Formulaciones(_db);

        var base2 = await adaptador.ObtenerAsync(Chuleta, new Cantidad(2.00000m), CancellationToken.None);
        var fraccion = await adaptador.ObtenerAsync(Chuleta, new Cantidad(1.23457m), CancellationToken.None);

        var porUnidad = base2.Insumos.Single(i => i.IdArticulo == TomateRojo).Cantidad.Valor / 2m;
        var esperado = porUnidad * 1.23457m;
        fraccion.Insumos.Single(i => i.IdArticulo == TomateRojo).Cantidad.Valor.ShouldBe(esperado, 0.00002m);
    }

    [Fact]
    public async Task Catalogo_consulta_sin_error_contra_el_esquema_real()
    {
        var catalogo = await new CatalogoArticulos(_db).ObtenerAsync(Articulos1052, CancellationToken.None);

        catalogo.ShouldContainKey(Chuleta);
        catalogo.Keys.ShouldBeSubsetOf(Articulos1052);
    }

    [Fact]
    public async Task Existencias_de_la_bodega_59_consultan_sin_error_contra_el_esquema_real()
    {
        var existencias = await new Existencias(_db).ObtenerAsync(Esperanza, MateriasPrimas1052, CancellationToken.None);

        existencias.Keys.ShouldBeSubsetOf(MateriasPrimas1052);
    }
}
