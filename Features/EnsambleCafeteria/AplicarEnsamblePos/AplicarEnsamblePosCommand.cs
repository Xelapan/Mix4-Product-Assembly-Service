using mix4_product_assembly_service.Common.Mediator;

namespace mix4_product_assembly_service.Features.EnsambleCafeteria.AplicarEnsamblePos;

public sealed record AplicarEnsamblePosCommand(int IdEnsamblePos, string? CodigoEmpleado) : ICommand<AplicarEnsamblePosDto>;
