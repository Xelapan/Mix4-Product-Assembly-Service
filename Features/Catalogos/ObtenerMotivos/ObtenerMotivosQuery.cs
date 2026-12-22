using mix4_product_assembly_service.Common.Mediator;

namespace mix4_product_assembly_service.Features.Catalogos.ObtenerMotivos;

public sealed record ObtenerMotivosQuery(bool SoloUsados = false, int? IdDestino = null) : IQuery<IReadOnlyList<MotivoDto>>;
