using mix4_product_assembly_service.Common.Mediator;
using mix4_product_assembly_service.Features.EnsambleCafeteria.Consultas.ObtenerDetalle;
using mix4_product_assembly_service.Features.EnsambleCafeteria.Consultas.ObtenerMateriasPrimasDescargadas;

namespace mix4_product_assembly_service.Features.EnsambleCafeteria.Consultas.DetalleHistorialRevision;

/// <summary>
/// Detalle de solo lectura de un ensamble ya aplicado o rechazado para el revisor del destino.
/// Incluye las materias primas descargadas cuando el ensamble tiene egreso.
/// </summary>
public sealed record ObtenerDetalleHistorialRevisionQuery(int IdEnsamblePos) : IQuery<DetalleHistorialRevisionDto>;

public sealed record DetalleHistorialRevisionDto : DetalleEnsamblePosDto
{
    public DetalleHistorialRevisionDto(
        DetalleEnsamblePosDto detalle,
        MateriasPrimasDescargadasDto? materiasPrimas) : base(detalle) =>
        MateriasPrimas = materiasPrimas;

    public MateriasPrimasDescargadasDto? MateriasPrimas { get; init; }
}
