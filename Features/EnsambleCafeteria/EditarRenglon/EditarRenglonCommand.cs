using mix4_product_assembly_service.Common.Mediator;
using mix4_product_assembly_service.Features.EnsambleCafeteria.Comun;

namespace mix4_product_assembly_service.Features.EnsambleCafeteria.EditarRenglon;

public sealed record EditarRenglonCommand(
    int IdEnsamblePos,
    int IdRenglon,
    int IdPlatillo,
    decimal Cantidad,
    IReadOnlyList<OpcionEntradaDto> Opciones) : ICommand<int>;
