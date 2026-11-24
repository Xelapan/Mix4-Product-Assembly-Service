using mix4_product_assembly_service.Common.Mediator;

namespace mix4_product_assembly_service.Features.EnsambleCafeteria.EliminarEnsamblePos;

public sealed record EliminarEnsamblePosCommand(int IdEnsamblePos) : ICommand;
