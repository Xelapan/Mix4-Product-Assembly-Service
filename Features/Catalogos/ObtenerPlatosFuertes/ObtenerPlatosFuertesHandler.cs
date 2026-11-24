using AutoMapper;
using AutoMapper.QueryableExtensions;
using MediatR;
using Microsoft.EntityFrameworkCore;
using mix4_product_assembly_service.Infrastructure.Persistence;

namespace mix4_product_assembly_service.Features.Catalogos.ObtenerPlatosFuertes;

/// <summary>
/// Platos fuertes con fórmula autorizada y opciones POS, del nombre más corto al más largo. Sin texto de búsqueda
/// devuelve los primeros <see cref="MaximoSinBuscar"/>; con texto, las primeras <see cref="MaximoConBuscar"/> coincidencias.
/// </summary>
public class ObtenerPlatosFuertesHandler(
    EnsambleCafDbContext db,
    IMapper mapper) : IRequestHandler<ObtenerPlatosFuertesQuery, IReadOnlyList<PlatoFuerteDto>>
{
    public const int MaximoSinBuscar = 5;
    public const int MaximoConBuscar = 10;

    public async Task<IReadOnlyList<PlatoFuerteDto>> Handle(ObtenerPlatosFuertesQuery request, CancellationToken cancellationToken)
    {
        var texto = request.Buscar?.Trim();
        var hayBusqueda = !string.IsNullOrEmpty(texto);

        var platosFuertes = db.Articulos
            .AsNoTracking()
            .Where(a => a.Debaja == null && a.IdCategoriaArticulo == 19)
            .Where(a => db.Formulaciones.Any(f => f.IdArticulo == a.IdArticulo && f.IdEstado == 4 && f.Debaja == null))
            .Where(a => db.OpcionesPos.Any(o => o.IdArticuloPadre == a.AliasPos && o.Debaja == null));

        if (hayBusqueda)
            platosFuertes = platosFuertes.Where(a => a.Nombre!.Contains(texto!));

        var platos = await platosFuertes
            .OrderBy(a => a.Nombre!.Length)
            .ThenBy(a => a.Nombre)
            .Take(hayBusqueda ? MaximoConBuscar : MaximoSinBuscar)
            .ProjectTo<PlatoFuerteDto>(mapper.ConfigurationProvider)
            .ToListAsync(cancellationToken);

        return platos;
    }
}
