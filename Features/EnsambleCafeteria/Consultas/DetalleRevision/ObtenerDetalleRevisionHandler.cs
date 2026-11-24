using MediatR;
using mix4_product_assembly_service.Features.EnsambleCafeteria.Consultas.ObtenerDetalle;
using mix4_product_assembly_service.Features.EnsambleCafeteria.VistaPrevia;

namespace mix4_product_assembly_service.Features.EnsambleCafeteria.Consultas.DetalleRevision;

/// <summary>
/// Compone el detalle y la vista previa con las mismas consultas de siempre, pidiéndolas «para revisión»: la autorización la hace
/// cada una (rol, destino asignado y En revisión) y no se repite la lectura ni el cálculo.
/// </summary>
public class ObtenerDetalleRevisionHandler(IMediator mediator) : IRequestHandler<ObtenerDetalleRevisionQuery, DetalleRevisionDto>
{
    public async Task<DetalleRevisionDto> Handle(ObtenerDetalleRevisionQuery request, CancellationToken ct)
    {
        var detalle = await mediator.Send(new ObtenerDetalleQuery(request.IdEnsamblePos, ParaRevision: true), ct);
        var vistaPrevia = await mediator.Send(
            new VistaPreviaQuery(request.IdEnsamblePos, Renglon: null, IdRenglonEditado: null, ParaRevision: true), ct);

        return new DetalleRevisionDto(detalle, vistaPrevia);
    }
}
