using mix4_product_assembly_service.Common.Mediator;

namespace mix4_product_assembly_service.Features.EnsambleCafeteria.Consultas.ObtenerMateriasPrimasDescargadas;

/// <summary>Materias primas descargadas por el egreso del ensamble.</summary>
public sealed record ObtenerMateriasPrimasDescargadasQuery(
    int IdEnsamblePos,
    bool ParaHistorialRevision = false) : IQuery<MateriasPrimasDescargadasDto>;
