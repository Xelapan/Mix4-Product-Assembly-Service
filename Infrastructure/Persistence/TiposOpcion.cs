using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using mix4_product_assembly_service.Infrastructure.Persistence.Modelos;

namespace mix4_product_assembly_service.Infrastructure.Persistence;

/// <summary>
/// Tipos de opción y opciones de un platillo desde el SP de MIX3 <c>Pos_BusquedaOpcion</c>, solo lectura.
/// Incluye saneamiento de resultados y respaldo seguro si <c>Pos_Opcion.IdOpcionTipo</c> contiene valores no-GUID
/// que provocan error de conversión <c>8169</c> dentro del SP.
/// </summary>
public static class TiposOpcion
{
    private const int ErrorConversionUniqueIdentifier = 8169;

    /// <summary>
    /// Tipos de opción (<c>IdOpcionTipo</c> y nombre) del platillo con ese alias POS.
    /// </summary>
    public static async Task<IReadOnlyList<TipoOpcionFila>> ObtenerTiposOpcionAsync(
        this EnsambleCafDbContext db, string aliasPos, CancellationToken ct)
    {
        try
        {
            var filas = await db.Set<TipoOpcionFila>()
                .FromSql($"exec Pos_BusquedaOpcion @TipoBusqueda = 1, @idarticulo = {aliasPos}")
                .AsNoTracking()
                .ToListAsync(ct);

            return SanearTipos(filas);
        }
        catch (SqlException ex) when (ex.Number == ErrorConversionUniqueIdentifier)
        {
            return await ObtenerTiposOpcionFallbackAsync(db, aliasPos, ct);
        }
    }

    /// <summary>
    /// Opciones de un tipo específico del platillo con ese alias POS.
    /// </summary>
    public static async Task<List<OpcionFila>> ObtenerOpcionesPorTipoAsync(
        this EnsambleCafDbContext db, string aliasPos, string idOpcionTipo, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(idOpcionTipo))
            return [];

        var tipoNormalizado = idOpcionTipo.Trim();
        try
        {
            var filas = await db.Set<OpcionFila>()
                .FromSql($"exec Pos_BusquedaOpcion @TipoBusqueda = 2, @idarticulo = {aliasPos}, @idopciontipo = {tipoNormalizado}")
                .AsNoTracking()
                .ToListAsync(ct);

            return filas
                .Where(o => o.IdArticulo > 0)
                .DistinctBy(o => o.IdArticulo)
                .ToList();
        }
        catch (SqlException ex) when (ex.Number == ErrorConversionUniqueIdentifier)
        {
            return [];
        }
    }

    private static List<TipoOpcionFila> SanearTipos(IEnumerable<TipoOpcionFila> filas) =>
        filas
            .Where(t => !string.IsNullOrWhiteSpace(t.IdOpcionTipo))
            .Select(t => new TipoOpcionFila
            {
                IdOpcionTipo = t.IdOpcionTipo.Trim(),
                OpcionTipo = t.OpcionTipo?.Trim() ?? string.Empty,
            })
            .DistinctBy(t => t.IdOpcionTipo, StringComparer.OrdinalIgnoreCase)
            .ToList();

    private static async Task<IReadOnlyList<TipoOpcionFila>> ObtenerTiposOpcionFallbackAsync(
        EnsambleCafDbContext db, string aliasPos, CancellationToken ct)
    {
        var idsTexto = await db.OpcionesPos
            .AsNoTracking()
            .Where(o => o.IdArticuloPadre == aliasPos && o.Debaja == null)
            .Join(
                db.Articulos.AsNoTracking(),
                o => o.IdArticulo,
                a => a.AliasPos,
                (o, _) => o.IdOpcionTipo)
            .Distinct()
            .ToListAsync(ct);

        var guidsValidos = idsTexto
            .Select(id => Guid.TryParse(id?.Trim(), out var g) ? g : (Guid?)null)
            .Where(g => g.HasValue)
            .Select(g => g!.Value)
            .Distinct()
            .ToList();

        if (guidsValidos.Count == 0)
            return [];

        var tipos = await db.TiposOpcionPos
            .AsNoTracking()
            .Where(t => guidsValidos.Contains(t.IdOpcionTipo))
            .OrderBy(t => t.Nombre)
            .Select(t => new TipoOpcionFila
            {
                IdOpcionTipo = t.IdOpcionTipo.ToString(),
                OpcionTipo = t.Nombre,
            })
            .ToListAsync(ct);

        return SanearTipos(tipos);
    }
}
