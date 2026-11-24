using Microsoft.EntityFrameworkCore;
using mix4_product_assembly_service.Domain.Comun;
using mix4_product_assembly_service.Domain.Calculo;
using mix4_product_assembly_service.Domain.Puertos;
using mix4_product_assembly_service.Infrastructure.Persistence;

namespace mix4_product_assembly_service.Infrastructure.Persistence;

/// <summary>Nombre, costo y precio de catálogo desde <c>Gen_Articulo</c>.</summary>
public sealed class CatalogoArticulos(EnsambleCafDbContext db) : ICatalogoArticulos
{
    public async Task<IReadOnlyDictionary<int, ArticuloCatalogo>> ObtenerAsync(
        IReadOnlyCollection<int> idsArticulo, CancellationToken ct)
    {
        var ids = idsArticulo.ToList();
        if (ids.Count == 0)
            return new Dictionary<int, ArticuloCatalogo>();

        var filas = await db.Articulos.AsNoTracking()
            .Where(a => ids.Contains(a.IdArticulo))
            .Select(a => new { a.IdArticulo, a.Nombre, a.Costo, a.Precio })
            .ToListAsync(ct);

        return filas.ToDictionary(
            a => a.IdArticulo,
            a => new ArticuloCatalogo(a.IdArticulo, a.Nombre ?? "", new Monto(a.Costo), new Monto(a.Precio)));
    }
}
