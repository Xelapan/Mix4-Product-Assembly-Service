using AutoMapper;
using AutoMapper.QueryableExtensions;
using MediatR;
using Microsoft.EntityFrameworkCore;
using mix4_product_assembly_service.Common.Security;
using mix4_product_assembly_service.Infrastructure.Persistence;

namespace mix4_product_assembly_service.Features.Catalogos.ObtenerBodegasUsuario;

public class ObtenerBodegasUsuarioHandler(
    EnsambleCafDbContext db,
    IAutorizacionCafeteria autorizacion,
    IMapper mapper) : IRequestHandler<ObtenerBodegasUsuarioQuery, IReadOnlyList<BodegaDto>>
{
    public async Task<IReadOnlyList<BodegaDto>> Handle(ObtenerBodegasUsuarioQuery request, CancellationToken cancellationToken)
    {
        var permitidas = await autorizacion.ObtenerBodegasPermitidasAsync(cancellationToken);
        if (permitidas.Count == 0)
        {
            return Array.Empty<BodegaDto>();
        }

        var bodegas = await db.Entidades
            .AsNoTracking()
            .Where(e => permitidas.Contains(e.IdEntidad))
            .ProjectTo<BodegaDto>(mapper.ConfigurationProvider)
            .ToListAsync(cancellationToken);

        return bodegas.ParaMostrar();
    }
}
