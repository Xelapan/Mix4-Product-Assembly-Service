using AutoMapper;
using AutoMapper.QueryableExtensions;
using MediatR;
using Microsoft.EntityFrameworkCore;
using mix4_product_assembly_service.Common.Configuration;
using mix4_product_assembly_service.Features.Catalogos.ObtenerBodegasUsuario;
using mix4_product_assembly_service.Infrastructure.Persistence;

namespace mix4_product_assembly_service.Features.Catalogos.ObtenerBodegasDestino;

public class ObtenerBodegasDestinoHandler(
    EnsambleCafDbContext db,
    ConfiguracionEntidades entidades,
    IMapper mapper) : IRequestHandler<ObtenerBodegasDestinoQuery, IReadOnlyList<BodegaDto>>
{
    public async Task<IReadOnlyList<BodegaDto>> Handle(ObtenerBodegasDestinoQuery request, CancellationToken cancellationToken)
    {
        var destinos = await db.Entidades
            .AsNoTracking()
            .Where(entidades.DestinoPermitido())
            .ProjectTo<BodegaDto>(mapper.ConfigurationProvider)
            .ToListAsync(cancellationToken);

        return destinos.ParaMostrar();
    }
}
