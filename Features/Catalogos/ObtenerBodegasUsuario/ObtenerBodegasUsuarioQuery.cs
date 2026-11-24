using mix4_product_assembly_service.Common.Mediator;

namespace mix4_product_assembly_service.Features.Catalogos.ObtenerBodegasUsuario;

public sealed record ObtenerBodegasUsuarioQuery : IQuery<IReadOnlyList<BodegaDto>>;
