using Microsoft.EntityFrameworkCore;
using mix4_product_assembly_service.Domain.EnsamblePos;
using mix4_product_assembly_service.Domain.Puertos;
using mix4_product_assembly_service.Infrastructure.Persistence.Modelos;
using mix4_product_assembly_service.Infrastructure.Persistence;

namespace mix4_product_assembly_service.Infrastructure.Persistence;

public class ConfiguracionOpciones(EnsambleCafDbContext db) : IConfiguracionOpciones
{
    public async Task<ConfiguracionPlatillo> ObtenerAsync(int idPlatillo, CancellationToken ct = default)
    {
        var articulo = await db.Articulos
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.IdArticulo == idPlatillo && a.Debaja == null, ct);

        if (articulo == null || articulo.IdCategoriaArticulo != 19)
        {
            return new ConfiguracionPlatillo(idPlatillo, false, new Dictionary<string, IReadOnlySet<int>>());
        }

        var tieneFormula = await db.Formulaciones
            .AsNoTracking()
            .AnyAsync(f => f.IdArticulo == idPlatillo && f.IdEstado == 4 && f.Debaja == null, ct);

        if (string.IsNullOrWhiteSpace(articulo.AliasPos))
        {
            return new ConfiguracionPlatillo(idPlatillo, tieneFormula, new Dictionary<string, IReadOnlySet<int>>());
        }

        var aliasPos = articulo.AliasPos.Trim();

        var tipos = await db.Set<TipoOpcionFila>()
            .FromSql($"exec Pos_BusquedaOpcion @TipoBusqueda = 1, @idarticulo = {aliasPos}")
            .AsNoTracking()
            .ToListAsync(ct);

        var opcionesPorTipo = new Dictionary<string, IReadOnlySet<int>>(StringComparer.OrdinalIgnoreCase);

        foreach (var tipo in tipos)
        {
            var idTipo = tipo.IdOpcionTipo.Trim().ToUpperInvariant();
            var opciones = await db.Set<OpcionFila>()
                .FromSql($"exec Pos_BusquedaOpcion @TipoBusqueda = 2, @idarticulo = {aliasPos}, @idopciontipo = {tipo.IdOpcionTipo}")
                .AsNoTracking()
                .ToListAsync(ct);

            var articulosSet = opciones.Select(o => o.IdArticulo).ToHashSet();
            opcionesPorTipo[idTipo] = articulosSet;
        }

        return new ConfiguracionPlatillo(idPlatillo, tieneFormula, opcionesPorTipo);
    }
}
