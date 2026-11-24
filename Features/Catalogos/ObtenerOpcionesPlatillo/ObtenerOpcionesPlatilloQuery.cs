using mix4_product_assembly_service.Common.Mediator;

namespace mix4_product_assembly_service.Features.Catalogos.ObtenerOpcionesPlatillo;

public sealed record ObtenerOpcionesPlatilloQuery(int IdPlatillo) : IQuery<IReadOnlyList<OpcionTipoDto>>;
