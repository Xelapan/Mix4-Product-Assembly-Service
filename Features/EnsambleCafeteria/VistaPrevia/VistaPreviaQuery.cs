using mix4_product_assembly_service.Common.Mediator;
using mix4_product_assembly_service.Features.EnsambleCafeteria.Comun;

namespace mix4_product_assembly_service.Features.EnsambleCafeteria.VistaPrevia;

/// <summary>
/// Vista previa de materias primas del ensamble más el renglón en captura. <paramref name="IdRenglonEditado"/>
/// indica el renglón guardado que el cajero está editando: se excluye del ensamble y lo reemplaza <paramref name="Renglon"/>.
/// </summary>
public sealed record VistaPreviaQuery(
    int IdEnsamblePos,
    RenglonEnCapturaDto? Renglon,
    int? IdRenglonEditado,
    bool ParaRevision = false) : IQuery<VistaPreviaDto>;

/// <summary>Renglón que el cajero está armando; todavía no se guarda.</summary>
public sealed record RenglonEnCapturaDto(
    int IdPlatillo,
    decimal Cantidad,
    IReadOnlyList<OpcionEntradaDto> Opciones);
