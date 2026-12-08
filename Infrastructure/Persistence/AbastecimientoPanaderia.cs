using Microsoft.EntityFrameworkCore;
using mix4_product_assembly_service.Domain.Puertos;

namespace mix4_product_assembly_service.Infrastructure.Persistence;

/// <summary>
/// Resuelve la panadería hermana de una cafetería (mismo <c>IdPadre</c>) y los artículos cubiertos bajo la
/// categoría padre configurada (<c>AbastecimientoPanaderia:IdCategoriaPadre</c>), leyendo la configuración en cada acceso.
/// </summary>
public sealed class AbastecimientoPanaderia(EnsambleCafDbContext db, IConfiguration configuration)
    : IAbastecimientoPanaderia
{
    private const int TipoEntidadCafeteriaPorDefecto = 5;
    private const int TipoEntidadPanaderiaPorDefecto = 4;
    private const int IdCategoriaPadrePorDefecto = 54;

    public async Task<int?> ObtenerPanaderiaHermanaAsync(int idCafeteria, CancellationToken ct = default)
    {
        var tipoCafeteria = configuration.GetValue("AbastecimientoPanaderia:TipoEntidadCafeteria", TipoEntidadCafeteriaPorDefecto);
        var tipoPanaderia = configuration.GetValue("AbastecimientoPanaderia:TipoEntidadPanaderia", TipoEntidadPanaderiaPorDefecto);

        var overridePanaderia = configuration.GetValue<int?>($"AbastecimientoPanaderia:PanaderiaPorCafeteria:{idCafeteria}");
        if (overridePanaderia is { } idOverride and > 0)
        {
            var esCafeteriaActiva = await db.Entidades
                .AsNoTracking()
                .AnyAsync(e => e.IdEntidad == idCafeteria && e.Debaja == null && e.IdTipoEntidad == tipoCafeteria, ct);
            if (!esCafeteriaActiva)
                return null;

            var panaderiaActiva = await db.Entidades
                .AsNoTracking()
                .AnyAsync(e => e.IdEntidad == idOverride && e.Debaja == null && e.IdTipoEntidad == tipoPanaderia, ct);
            if (panaderiaActiva)
                return idOverride;
        }

        return await db.Entidades
            .AsNoTracking()
            .Where(c => c.IdEntidad == idCafeteria && c.Debaja == null && c.IdTipoEntidad == tipoCafeteria && c.IdPadre.HasValue)
            .Join(
                db.Entidades.AsNoTracking().Where(p => p.Debaja == null && p.IdTipoEntidad == tipoPanaderia),
                c => c.IdPadre!.Value,
                p => p.IdPadre!.Value,
                (_, p) => p)
            .Where(p => p.IdEntidad != idCafeteria)
            .OrderBy(p => p.IdEntidad)
            .Select(p => (int?)p.IdEntidad)
            .FirstOrDefaultAsync(ct);
    }

    public async Task<IReadOnlySet<int>> ObtenerArticulosCubiertosAsync(
        IReadOnlyCollection<int> idsArticulos, CancellationToken ct = default)
    {
        if (idsArticulos.Count == 0)
            return new HashSet<int>();

        var idCategoriaPadre = configuration.GetValue("AbastecimientoPanaderia:IdCategoriaPadre", IdCategoriaPadrePorDefecto);
        if (idCategoriaPadre <= 0)
            return new HashSet<int>();

        var ids = await db.Articulos
            .AsNoTracking()
            .Where(a => idsArticulos.Contains(a.IdArticulo) && a.Debaja == null && a.IdCategoriaPos != null)
            .Where(a => db.CategoriasArticulo.Any(c =>
                c.IdPadre == idCategoriaPadre
                && c.Debaja == null
                && c.Uuid != null
                && c.Uuid.Trim().ToLower() == a.IdCategoriaPos!.Trim().ToLower()))
            .Select(a => a.IdArticulo)
            .ToListAsync(ct);

        return ids.ToHashSet();
    }
}
