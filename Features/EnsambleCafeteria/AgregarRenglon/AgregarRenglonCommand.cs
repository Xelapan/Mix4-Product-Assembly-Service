using mix4_product_assembly_service.Common.Mediator;
using mix4_product_assembly_service.Features.EnsambleCafeteria.Comun;

namespace mix4_product_assembly_service.Features.EnsambleCafeteria.AgregarRenglon;

public sealed record AgregarRenglonCommand(
    int IdEnsamblePos,
    int IdPlatillo,
    decimal Cantidad,
    IReadOnlyList<OpcionEntradaDto> Opciones) : ICommand<int>;
