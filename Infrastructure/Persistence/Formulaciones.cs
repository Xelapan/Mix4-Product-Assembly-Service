using Microsoft.EntityFrameworkCore;
using mix4_product_assembly_service.Domain.Comun;
using mix4_product_assembly_service.Domain.Calculo;
using mix4_product_assembly_service.Domain.Puertos;
using mix4_product_assembly_service.Infrastructure.Persistence;
using mix4_product_assembly_service.Infrastructure.Persistence.Modelos;

namespace mix4_product_assembly_service.Infrastructure.Persistence;

/// <summary>
/// Fórmulas autorizadas desde Mix3. El conteo y los precios usan LINQ; el escalado por
/// rendimiento y la conversión de unidades los resuelve <c>Pro_ObtenerFormulacion</c>.
/// </summary>
public sealed class Formulaciones(EnsambleCafDbContext db) : IFormulaciones
{
    /// <summary>IdEstado de una fórmula autorizada (mismo filtro que Pro_ObtenerFormulacion).</summary>
    private const int EstadoAutorizada = 4;

    public async Task<FormulacionArticulo> ObtenerAsync(int idArticulo, Cantidad cantidadTotal, CancellationToken ct) =>
        (await ObtenerVariasAsync([new ItemSolicitado(idArticulo, cantidadTotal)], ct))[0];

    // El conteo y la lectura de precios son uno por llamada, no uno por artículo: cada consulta es un viaje a la base y
    // solo el SP, que no admite varios artículos, se ejecuta por (artículo, cantidad).
    public async Task<IReadOnlyList<FormulacionArticulo>> ObtenerVariasAsync(IReadOnlyList<ItemSolicitado> items, CancellationToken ct)
    {
        if (items.Count == 0)
            return [];

        var autorizadasPorArticulo = await ContarAutorizadasAsync(items.Select(i => i.IdArticulo).Distinct().ToList(), ct);

        var lineasPorItem = new Dictionary<ItemSolicitado, List<LineaFormulacion>>();
        foreach (var item in items.Distinct())
        {
            // 0 → sin fórmula; > 1 → error de configuración. En ambos casos no se ejecuta el SP.
            if (autorizadasPorArticulo.GetValueOrDefault(item.IdArticulo) == 1)
                lineasPorItem[item] = await EjecutarProcedimientoAsync(item, ct);
        }

        var articulosInsumo = await LeerArticulosInsumoAsync(
            lineasPorItem.Values.SelectMany(l => l).Select(l => l.IdItemMP).Distinct().ToList(), ct);

        return items
            .Select(item => lineasPorItem.TryGetValue(item, out var lineas)
                ? new FormulacionArticulo(
                    1,
                    lineas
                        .Where(l => !articulosInsumo.TryGetValue(l.IdItemMP, out var info) || !info.DeBaja)
                        .Select(l => AInsumo(l, articulosInsumo))
                        .ToList())
                : new FormulacionArticulo(autorizadasPorArticulo.GetValueOrDefault(item.IdArticulo), []))
            .ToList();
    }

    private async Task<Dictionary<int, int>> ContarAutorizadasAsync(List<int> idsArticulo, CancellationToken ct) =>
        await db.Formulaciones.AsNoTracking()
            .Where(f => idsArticulo.Contains(f.IdArticulo) && f.IdEstado == EstadoAutorizada
                        && f.Debaja == null && f.Articulo.Debaja == null)
            .GroupBy(f => f.IdArticulo)
            .Select(g => new { IdArticulo = g.Key, Autorizadas = g.Count() })
            .ToDictionaryAsync(g => g.IdArticulo, g => g.Autorizadas, ct);

    // Única excepción con SQL en string: EF no puede consultar un SP con LINQ.
    // Interpolado, por tanto parametrizado; sin componer más operadores sobre el SP.
    private async Task<List<LineaFormulacion>> EjecutarProcedimientoAsync(ItemSolicitado item, CancellationToken ct) =>
        await db.LineasFormulacion
            .FromSql($"exec Pro_ObtenerFormulacion @IdArticulo = {item.IdArticulo}, @Cantidad = {item.Cantidad.Valor}")
            .AsNoTracking()
            .ToListAsync(ct);

    private async Task<Dictionary<int, (decimal Precio, bool DeBaja)>> LeerArticulosInsumoAsync(
        List<int> idsMateriaPrima, CancellationToken ct) =>
        idsMateriaPrima.Count == 0
            ? []
            : await db.Articulos.AsNoTracking()
                .Where(a => idsMateriaPrima.Contains(a.IdArticulo))
                .Select(a => new { a.IdArticulo, a.Precio, DeBaja = a.Debaja != null })
                .ToDictionaryAsync(a => a.IdArticulo, a => (a.Precio, a.DeBaja), ct);

    private static Insumo AInsumo(
        LineaFormulacion linea,
        IReadOnlyDictionary<int, (decimal Precio, bool DeBaja)> articulosInsumo) => new(
        linea.IdItemMP,
        linea.ItemMp ?? $"Artículo {linea.IdItemMP}",
        new Cantidad(linea.CantidadMP),
        new Monto(linea.Costo),
        new Monto(articulosInsumo.TryGetValue(linea.IdItemMP, out var info) ? info.Precio : 0m),
        linea.Gasto,
        linea.ControlExistencias);
}
