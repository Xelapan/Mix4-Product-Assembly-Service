using mix4_product_assembly_service.Common.Mediator;

namespace mix4_product_assembly_service.Features.Catalogos.ObtenerMotivos;

public sealed record ObtenerMotivosQuery : IQuery<IReadOnlyList<MotivoDto>>;
