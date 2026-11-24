using Microsoft.EntityFrameworkCore;
using mix4_product_assembly_service.Infrastructure.Persistence.Modelos;
using mix4_product_assembly_service.Infrastructure.Persistence;

namespace mix4_product_assembly_service.Infrastructure.Persistence;

/// <summary>
/// Tipos de opción de un platillo desde el SP de MIX3 <c>Pos_BusquedaOpcion</c> (<c>@TipoBusqueda = 1</c>), solo lectura.
/// Los slices de consulta lo usan para mostrar el nombre del tipo sin ejecutar SQL.
/// </summary>
public static class TiposOpcion
{
    /// <summary>
    /// Tipos de opción (<c>IdOpcionTipo</c> y nombre) del platillo con ese alias POS. El alias va como parámetro
    /// (<c>FromSql</c> interpolado).
    /// </summary>
    public static async Task<IReadOnlyList<TipoOpcionFila>> ObtenerTiposOpcionAsync(
        this EnsambleCafDbContext db, string aliasPos, CancellationToken ct)
    {
        return await db.Set<TipoOpcionFila>()
            .FromSql($"exec Pos_BusquedaOpcion @TipoBusqueda = 1, @idarticulo = {aliasPos}")
            .AsNoTracking()
            .ToListAsync(ct);
    }
}
