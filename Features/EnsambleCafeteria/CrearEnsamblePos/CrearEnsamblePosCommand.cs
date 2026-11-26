using mix4_product_assembly_service.Common.Mediator;

namespace mix4_product_assembly_service.Features.EnsambleCafeteria.CrearEnsamblePos;

public sealed record CrearEnsamblePosCommand(int IdBodega) : ICommand<int>;
