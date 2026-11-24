using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using mix4_product_assembly_service.Common.Discovery;

namespace mix4_product_assembly_service.Features.EnsambleCafeteria.EliminarRenglon;

public class EliminarRenglonEndpoint : IFeatureModule
{
    public void MapRoutes(IEndpointRouteBuilder app)
    {
        app.MapDelete("/pos/{id:int}/renglones/{idRenglon:int}", async (
            int id,
            int idRenglon,
            IMediator mediator) =>
        {
            var command = new EliminarRenglonCommand(id, idRenglon);
            await mediator.Send(command);
            return Results.NoContent();
        });
    }
}
