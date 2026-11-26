using mix4_product_assembly_service.Common.Mediator;

namespace mix4_product_assembly_service.Features.EnsambleCafeteria.Consultas.ObtenerDetalle;

/// <summary>
/// Detalle de un ensamble. Con <paramref name="ParaHistorialRevision"/> lo lee el usuario del destino asignado
/// (completados y aplicados) en lugar de quien tiene la bodega de origen.
/// </summary>
public sealed record ObtenerDetalleQuery(
    int IdEnsamblePos,
    bool ParaHistorialRevision = false) : IQuery<DetalleEnsamblePosDto>;
