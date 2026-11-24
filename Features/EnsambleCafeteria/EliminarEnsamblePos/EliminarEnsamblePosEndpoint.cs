using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using mix4_product_assembly_service.Common.Discovery;

namespace mix4_product_assembly_service.Features.EnsambleCafeteria.EliminarEnsamblePos;

public class EliminarEnsamblePosEndpoint : IFeatureModule
{
    public void MapRoutes(IEndpointRouteBuilder app)
    {
        app.MapDelete("/pos/{id:int}", async (int id, IMediator mediator) =>
        {
            await mediator.Send(new EliminarEnsamblePosCommand(id));
            return Results.NoContent();
        });
    }
}
