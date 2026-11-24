using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using mix4_product_assembly_service.Common.Discovery;

namespace mix4_product_assembly_service.Features.Catalogos.ObtenerBodegasDestino;

public class ObtenerBodegasDestinoEndpoint : IFeatureModule
{
    public void MapRoutes(IEndpointRouteBuilder app)
    {
        app.MapGet("/catalogos/destinos", async (IMediator mediator, CancellationToken ct) =>
        {
            var resultado = await mediator.Send(new ObtenerBodegasDestinoQuery(), ct);
            return Results.Ok(resultado);
        });
    }
}
