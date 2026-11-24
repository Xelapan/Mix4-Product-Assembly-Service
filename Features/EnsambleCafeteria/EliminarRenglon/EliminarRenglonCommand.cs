using mix4_product_assembly_service.Common.Mediator;

namespace mix4_product_assembly_service.Features.EnsambleCafeteria.EliminarRenglon;

public sealed record EliminarRenglonCommand(int IdEnsamblePos, int IdRenglon) : ICommand;
