using mix4_product_assembly_service.Common.Mediator;

namespace mix4_product_assembly_service.Features.EnsambleCafeteria.Consultas.ObtenerDetalle;

/// <summary>
/// Detalle de un ensamble. Con <paramref name="ParaRevision"/> lo lee el revisor del destino (rol y destino asignado, solo En
/// revisión) en lugar de quien tiene la bodega de origen; con <paramref name="ParaHistorialRevision"/> lo lee el revisor del
/// destino cuando ya fue aplicado o rechazado.
/// </summary>
public sealed record ObtenerDetalleQuery(
    int IdEnsamblePos,
    bool ParaRevision = false,
    bool ParaHistorialRevision = false) : IQuery<DetalleEnsamblePosDto>;
