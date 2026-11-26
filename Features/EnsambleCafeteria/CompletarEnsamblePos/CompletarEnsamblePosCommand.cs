using mix4_product_assembly_service.Common.Mediator;

namespace mix4_product_assembly_service.Features.EnsambleCafeteria.CompletarEnsamblePos;

public sealed record CompletarEnsamblePosCommand(int IdEnsamblePos, string? CodigoEmpleado) : ICommand;
