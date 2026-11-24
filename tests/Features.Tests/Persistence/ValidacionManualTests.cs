using System.Diagnostics;
using Microsoft.EntityFrameworkCore;
using mix4_product_assembly_service.Domain.Comun;
using mix4_product_assembly_service.Domain.Calculo;
using mix4_product_assembly_service.Infrastructure.Persistence;
using Shouldly;
using Xunit.Abstractions;

namespace Features.Tests.Persistence;

/// <summary>
/// Validación manual de forma contra MIXJulio. Verifica forma y tiempo,
/// no montos: los costos de MIXJulio difieren del ensamble. Requiere MIX_LECTURA_CONNECTION.
/// </summary>
[Trait("Category", "Manual")]
public class ValidacionManualTests : IDisposable
{
    private const int Esperanza = 59, ParqueCentral = 269, PanQ050 = 6374;
    private readonly EnsambleCafDbContext _db;
    private readonly ServicioCalculoEnsamble _servicio;
    private readonly ITestOutputHelper _salida;

    public ValidacionManualTests(ITestOutputHelper salida)
    {
        _salida = salida;
        var cadena = Environment.GetEnvironmentVariable("MIX_LECTURA_CONNECTION");
        if (string.IsNullOrWhiteSpace(cadena))
            throw new InvalidOperationException("Falta la variable de entorno MIX_LECTURA_CONNECTION.");
        _db = new EnsambleCafDbContext(new DbContextOptionsBuilder<EnsambleCafDbContext>()
            .UseSqlServer(cadena, o => o.UseCompatibilityLevel(130)).Options);
        _servicio = new ServicioCalculoEnsamble(
            new Formulaciones(_db), new CatalogoArticulos(_db), new Existencias(_db));
    }

    public void Dispose() => _db.Dispose();

    private static ItemSolicitado I(int id, decimal cantidad) => new(id, new Cantidad(cantidad));

    /// <summary>Ítems del 1052 (Ids reales del ensamble).</summary>
    private static readonly ItemSolicitado[] Items1052 =
    [
        I(15709, 4), I(6469, 4), I(18182, 4), I(6545, 4),
        I(15709, 2), I(6469, 2), I(6608, 2), I(27738, 2),
        I(25523, 2), I(6540, 2), I(18817, 2), I(18182, 2), I(6545, 2), I(27739, 2),
    ];

    /// <summary>
    /// Ítems del 1053 con Ids reales de MIXJulio (Pos_Opcion de Tipico 6528, Los altos 17672, Cordon Bleu 6508).
    /// «Cafe Termo» del ensamble es 6570 «Cafe» en MIXJulio.
    /// </summary>
    private static readonly ItemSolicitado[] Items1053 =
    [
        I(6528, 3), I(20093, 3), I(6537, 3), I(17925, 3), I(6570, 3),
        I(17672, 2), I(15405, 2), I(6538, 2), I(16164, 2), I(6514, 2), I(6570, 2),
        I(6508, 2), I(6540, 2), I(6541, 2), I(18182, 2), I(27738, 2),
    ];

    [Fact]
    public async Task Ningun_articulo_con_mas_de_una_formula_autorizada()
    {
        var multiples = await _db.Formulaciones.AsNoTracking()
            .Where(f => f.IdEstado == 4 && f.Debaja == null && f.Articulo.Debaja == null)
            .GroupBy(f => f.IdArticulo)
            .Where(g => g.Count() > 1)
            .Select(g => new { IdArticulo = g.Key, Formulas = g.Count() })
            .ToListAsync();

        foreach (var m in multiples) _salida.WriteLine($"{m.IdArticulo}: {m.Formulas} fórmulas");
        multiples.ShouldBeEmpty();
    }

    [Fact]
    public async Task Forma_del_1052_en_Esperanza()
    {
        var r = await _servicio.CalcularAsync(Esperanza, Items1052);

        r.Items.Count.ShouldBe(10);
        r.Items.Count(i => i.Estado == EstadoItem.ConFormula).ShouldBe(6);
        r.Items.Count(i => i.Estado == EstadoItem.SinFormula).ShouldBe(4);
        r.MateriasPrimas.Count.ShouldBe(14);
        _salida.WriteLine($"MP {r.TotalMateriasPrimas} · ítems {r.TotalItems} · aplicable {r.EsAplicable} · {string.Join(" | ", r.Motivos)}");
    }

    [Fact]
    public async Task Forma_del_1052_en_Parque_Central_pide_24_panes()
    {
        var r = await _servicio.CalcularAsync(ParqueCentral, Items1052);

        r.MateriasPrimas.Single(m => m.Clave == new ClaveMateriaPrima(PanQ050, false)).Cantidad.Valor.ShouldBe(24.00000m);
        _salida.WriteLine($"Faltantes: {string.Join(" | ", r.Motivos)}");
    }

    [Fact]
    public async Task Tiempo_del_1053_menor_a_2_segundos()
    {
        for (var vez = 1; vez <= 3; vez++)
        {
            var reloj = Stopwatch.StartNew();
            var r = await _servicio.CalcularAsync(Esperanza, Items1053);
            reloj.Stop();
            _salida.WriteLine($"Corrida {vez}: {reloj.ElapsedMilliseconds} ms · {r.Items.Count} ítems · {r.MateriasPrimas.Count} MP");
            reloj.Elapsed.ShouldBeLessThan(TimeSpan.FromSeconds(2));
        }
    }
}
