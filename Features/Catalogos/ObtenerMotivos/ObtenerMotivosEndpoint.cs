using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using mix4_product_assembly_service.Common.Discovery;

namespace mix4_product_assembly_service.Features.Catalogos.ObtenerMotivos;

public class ObtenerMotivosEndpoint : IFeatureModule
{
    public void MapRoutes(IEndpointRouteBuilder app)
    {
        app.MapGet("/catalogos/motivos", async (IMediator mediator, CancellationToken ct, bool soloUsados = false, int? idDestino = null) =>
        {
            var resultado = await mediator.Send(new ObtenerMotivosQuery(soloUsados, idDestino), ct);
            return Results.Ok(resultado);
        });
    }
}
