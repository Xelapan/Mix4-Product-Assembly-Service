using mix4_product_assembly_service.Common.Mediator;

namespace mix4_product_assembly_service.Features.EnsambleCafeteria.CambiarEncabezado;

public sealed record CambiarEncabezadoCommand(
    int IdEnsamblePos,
    int? IdMotivo,
    string? Observaciones,
    int? IdDestino) : ICommand;
