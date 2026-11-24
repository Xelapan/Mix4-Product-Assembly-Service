using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using mix4_product_assembly_service.Common.Discovery;

namespace mix4_product_assembly_service.Features.EnsambleCafeteria.CrearEnsamblePos;

public class CrearEnsamblePosEndpoint : IFeatureModule
{
    public void MapRoutes(IEndpointRouteBuilder app)
    {
        app.MapPost("/pos", async (CrearEnsamblePosRequest request, IMediator mediator) =>
        {
            var command = new CrearEnsamblePosCommand(request.IdBodega, request.CodigoEmpleado);
            var id = await mediator.Send(command);
            return Results.Created($"/api/ensambles/pos/{id}", new { idEnsamblePos = id });
        });
    }
}

public sealed record CrearEnsamblePosRequest(int IdBodega, string? CodigoEmpleado = null);
