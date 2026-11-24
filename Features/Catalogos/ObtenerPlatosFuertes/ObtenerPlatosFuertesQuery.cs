using mix4_product_assembly_service.Common.Mediator;

namespace mix4_product_assembly_service.Features.Catalogos.ObtenerPlatosFuertes;

/// <summary>
/// <paramref name="Buscar"/> filtra por texto contenido en el nombre; sin texto se devuelven los primeros
/// platos fuertes por largo de nombre.
/// </summary>
public sealed record ObtenerPlatosFuertesQuery(string? Buscar = null) : IQuery<IReadOnlyList<PlatoFuerteDto>>;
