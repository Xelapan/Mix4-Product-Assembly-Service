using MediatR;
using mix4_product_assembly_service.Features.EnsambleCafeteria.Consultas.ObtenerDetalle;
using mix4_product_assembly_service.Features.EnsambleCafeteria.Consultas.ObtenerMateriasPrimasDescargadas;

namespace mix4_product_assembly_service.Features.EnsambleCafeteria.Consultas.DetalleHistorialRevision;

public class ObtenerDetalleHistorialRevisionHandler(IMediator mediator)
    : IRequestHandler<ObtenerDetalleHistorialRevisionQuery, DetalleHistorialRevisionDto>
{
    public async Task<DetalleHistorialRevisionDto> Handle(
        ObtenerDetalleHistorialRevisionQuery request, CancellationToken ct)
    {
        var detalle = await mediator.Send(
            new ObtenerDetalleQuery(request.IdEnsamblePos, ParaHistorialRevision: true), ct);

        var materiasPrimas = detalle.IdEgreso is not null
            ? await mediator.Send(
                new ObtenerMateriasPrimasDescargadasQuery(request.IdEnsamblePos, ParaHistorialRevision: true), ct)
            : null;

        return new DetalleHistorialRevisionDto(detalle, materiasPrimas);
    }
}
