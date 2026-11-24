using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using mix4_product_assembly_service.Common.Discovery;

namespace mix4_product_assembly_service.Features.Catalogos.ObtenerOpcionesPlatillo;

public class ObtenerOpcionesPlatilloEndpoint : IFeatureModule
{
    public void MapRoutes(IEndpointRouteBuilder app)
    {
        app.MapGet("/catalogos/platos-fuertes/{idPlatillo:int}/opciones", async (int idPlatillo, IMediator mediator, CancellationToken ct) =>
        {
            var resultado = await mediator.Send(new ObtenerOpcionesPlatilloQuery(idPlatillo), ct);
            return Results.Ok(resultado);
        });
    }
}
