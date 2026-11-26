using MediatR;
using mix4_product_assembly_service.Common.Discovery;

namespace mix4_product_assembly_service.Features.EnsambleCafeteria.CrearEnsamblePos;

public class CrearEnsamblePosEndpoint : IFeatureModule
{
    public void MapRoutes(IEndpointRouteBuilder app)
    {
        app.MapPost("/pos", async (CrearEnsamblePosRequest request, IMediator mediator) =>
        {
            var id = await mediator.Send(new CrearEnsamblePosCommand(request.IdBodega));
            return Results.Created($"/api/ensambles/pos/{id}", new { idEnsamblePos = id });
        });
    }
}

public sealed record CrearEnsamblePosRequest(int IdBodega);
