using mix4_product_assembly_service.Common.Mediator;
using mix4_product_assembly_service.Features.Catalogos.ObtenerBodegasUsuario;

namespace mix4_product_assembly_service.Features.Catalogos.ObtenerBodegasDestino;

public sealed record ObtenerBodegasDestinoQuery : IQuery<IReadOnlyList<BodegaDto>>;
