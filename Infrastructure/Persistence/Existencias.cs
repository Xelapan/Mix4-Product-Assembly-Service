using Microsoft.EntityFrameworkCore;
using mix4_product_assembly_service.Domain.Comun;
using mix4_product_assembly_service.Domain.Puertos;
using mix4_product_assembly_service.Infrastructure.Persistence;

namespace mix4_product_assembly_service.Infrastructure.Persistence;

/// <summary>
/// Existencias por bodega desde <c>Inv_Existencias</c>. Sin fila = no aparece (= 0).
/// </summary>
public sealed class Existencias(EnsambleCafDbContext db) : IExistencias
{
    public async Task<IReadOnlyDictionary<int, Cantidad>> ObtenerAsync(
        int idBodega, IReadOnlyCollection<int> idsArticulo, CancellationToken ct)
    {
        var ids = idsArticulo.ToList();
        if (ids.Count == 0)
            return new Dictionary<int, Cantidad>();

        var filas = await db.Existencias.AsNoTracking()
            .Where(e => e.IdEntidad == idBodega && ids.Contains(e.IdArticulo))
            .Select(e => new { e.IdArticulo, e.Cantidad })
            .ToListAsync(ct);

        return filas.ToDictionary(e => e.IdArticulo, e => new Cantidad(e.Cantidad));
    }
}
