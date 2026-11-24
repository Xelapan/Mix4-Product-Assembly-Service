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

        var motivos = await db.TiposMovimiento
            .AsNoTracking()
            .Where(m => ids.Contains(m.IdTipoMov) && m.Debaja == null)
            .ProjectTo<MotivoDto>(mapper.ConfigurationProvider)
            .ToListAsync(cancellationToken);

        // El orden es el de la configuración, que SQL no conoce.
        return [.. motivos.OrderBy(m => Array.IndexOf(ids, m.IdMotivo))];
    }
}
