using Microsoft.EntityFrameworkCore;
using mix4_product_assembly_service.Infrastructure.Persistence;

namespace mix4_product_assembly_service.Infrastructure.Persistence;

/// <summary>
/// Resolución de unidades de medida por defecto de artículos desde Mix3 (<c>Gen_Multiplos</c> tipo 1 y <c>Gen_UnidadMedida</c>).
/// Solo lectura con LINQ y <c>AsNoTracking</c>.
/// </summary>
public static class UnidadesArticulo
{
    public static async Task<Dictionary<int, string>> NombresAsync(
        EnsambleCafDbContext db, IReadOnlyCollection<int> idsArticulo, CancellationToken ct = default)
    {
        if (idsArticulo.Count == 0) return [];

        var filas = await (
            from m in db.UnidadesArticulo.AsNoTracking()
            where m.IdTipoMultiplo == 1 && idsArticulo.Contains(m.IdArticulo)
            join u in db.UnidadesMedida.AsNoTracking() on m.IdUnidadMedida equals u.IdUnidadMedida
            where u.Nombre != null
            select new { m.IdArticulo, Nombre = u.Nombre! }
        ).ToListAsync(ct);

        return filas.ToDictionary(f => f.IdArticulo, f => f.Nombre);
    }
}
