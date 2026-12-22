using AutoMapper;
using AutoMapper.QueryableExtensions;
using MediatR;
using Microsoft.EntityFrameworkCore;
using mix4_product_assembly_service.Common.Configuration;
using mix4_product_assembly_service.Infrastructure.Persistence;

namespace mix4_product_assembly_service.Features.Catalogos.ObtenerMotivos;

public class ObtenerMotivosHandler(
    EnsambleCafDbContext db,
    IMapper mapper,
    ConfiguracionEntidades entidades) : IRequestHandler<ObtenerMotivosQuery, IReadOnlyList<MotivoDto>>
{
    public async Task<IReadOnlyList<MotivoDto>> Handle(ObtenerMotivosQuery request, CancellationToken cancellationToken)
    {
        var ids = entidades.Motivos.ToArray();

        if (!request.SoloUsados)
        {
            var idsDestino = entidades.MotivosParaDestino(request.IdDestino).ToArray();
            if (idsDestino.Length == 0)
                return [];

            var motivos = await db.TiposMovimiento
                .AsNoTracking()
                .Where(m => idsDestino.Contains(m.IdTipoMov) && m.Debaja == null)
                .ProjectTo<MotivoDto>(mapper.ConfigurationProvider)
                .ToListAsync(cancellationToken);

            // El orden es el de la configuración, que SQL no conoce.
            return [.. motivos.OrderBy(m => Array.IndexOf(idsDestino, m.IdMotivo))];
        }

        var idsUsados = (await db.EnsamblesPos
            .AsNoTracking()
            .Where(e => e.Motivo != null)
            .Select(e => e.Motivo!)
            .Distinct()
            .ToListAsync(cancellationToken))
            .Select(m => m.Id)
            .Distinct()
            .ToArray();

        if (idsUsados.Length == 0)
            return [];

        var motivosFiltro = await db.TiposMovimiento
            .AsNoTracking()
            .Where(m => idsUsados.Contains(m.IdTipoMov))
            .ProjectTo<MotivoDto>(mapper.ConfigurationProvider)
            .ToListAsync(cancellationToken);

        return
        [
            .. motivosFiltro
                .OrderBy(m => Array.IndexOf(ids, m.IdMotivo) is var idx && idx >= 0 ? 0 : 1)
                .ThenBy(m => Array.IndexOf(ids, m.IdMotivo))
                .ThenBy(m => m.Nombre, StringComparer.OrdinalIgnoreCase)
        ];
    }
}
