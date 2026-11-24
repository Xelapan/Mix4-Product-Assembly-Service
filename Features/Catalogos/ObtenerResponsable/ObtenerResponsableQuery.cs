using mix4_product_assembly_service.Common.Mediator;
using mix4_product_assembly_service.Domain.Puertos;

namespace mix4_product_assembly_service.Features.Catalogos.ObtenerResponsable;

public sealed record ObtenerResponsableQuery(string CodigoEmpleado) : IQuery<Responsable>;
