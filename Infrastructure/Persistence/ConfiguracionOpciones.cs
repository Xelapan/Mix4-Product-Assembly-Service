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

        var tipos = await db.ObtenerTiposOpcionAsync(aliasPos, ct);

        var filasPorTipo = new List<(string IdTipo, List<OpcionFila> Opciones)>();
        foreach (var tipo in tipos)
        {
            var idTipo = tipo.IdOpcionTipo.Trim().ToUpperInvariant();
            var opciones = await db.ObtenerOpcionesPorTipoAsync(aliasPos, tipo.IdOpcionTipo, ct);
            filasPorTipo.Add((idTipo, opciones));
        }

        var idsOpciones = filasPorTipo.SelectMany(x => x.Opciones).Select(o => o.IdArticulo).Distinct().ToList();
        var activos = idsOpciones.Count == 0
            ? []
            : (await db.Articulos
                .AsNoTracking()
                .Where(a => idsOpciones.Contains(a.IdArticulo) && a.Debaja == null)
                .Select(a => a.IdArticulo)
                .ToListAsync(ct))
                .ToHashSet();

        var opcionesPorTipo = new Dictionary<string, IReadOnlySet<int>>(StringComparer.OrdinalIgnoreCase);
        foreach (var (idTipo, opciones) in filasPorTipo)
        {
            opcionesPorTipo[idTipo] = opciones
                .Where(o => activos.Contains(o.IdArticulo))
                .Select(o => o.IdArticulo)
                .ToHashSet();
        }

        return new ConfiguracionPlatillo(idPlatillo, tieneFormula, opcionesPorTipo);
    }
}
