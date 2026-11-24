using mix4_product_assembly_service.Common.Mediator;
using mix4_product_assembly_service.Features.EnsambleCafeteria.Consultas.ObtenerDetalle;
using mix4_product_assembly_service.Features.EnsambleCafeteria.VistaPrevia;

namespace mix4_product_assembly_service.Features.EnsambleCafeteria.Consultas.DetalleRevision;

/// <summary>
/// Detalle de un ensamble En revisión para su revisor, de solo lectura: el mismo detalle de siempre más la vista previa de lo
/// guardado, con sus faltantes. Exige el rol de revisión y que el destino esté asignado al usuario.
/// </summary>
public sealed record ObtenerDetalleRevisionQuery(int IdEnsamblePos) : IQuery<DetalleRevisionDto>;

/// <summary>El detalle del ensamble y, en <see cref="VistaPrevia"/>, lo que pasaría al aplicarlo.</summary>
public sealed record DetalleRevisionDto : DetalleEnsamblePosDto
{
    public DetalleRevisionDto(DetalleEnsamblePosDto detalle, VistaPreviaDto vistaPrevia) : base(detalle) =>
        VistaPrevia = vistaPrevia;

    public VistaPreviaDto VistaPrevia { get; init; }
}
