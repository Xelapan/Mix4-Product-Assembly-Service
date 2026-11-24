using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using mix4_product_assembly_service.Common.Discovery;

namespace mix4_product_assembly_service.Features.Catalogos.ObtenerPlatosFuertes;

public class ObtenerPlatosFuertesEndpoint : IFeatureModule
{
    public void MapRoutes(IEndpointRouteBuilder app)
    {
        app.MapGet("/catalogos/platos-fuertes", async ([AsParameters] ObtenerPlatosFuertesQuery query, IMediator mediator, CancellationToken ct) =>
            Results.Ok(await mediator.Send(query, ct)));
    }
}
