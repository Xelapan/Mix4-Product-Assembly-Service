using MediatR;
using mix4_product_assembly_service.Common.Discovery;

namespace mix4_product_assembly_service.Features.EnsambleCafeteria.EnviarARevision;

/// <summary><c>POST /api/ensambles/pos/{id}/enviar-revision</c>: sin cuerpo; responde 204.</summary>
public class EnviarARevisionEndpoint : IFeatureModule
{
    public void MapRoutes(IEndpointRouteBuilder app)
    {
        app.MapPost("/pos/{id:int}/enviar-revision", async (int id, IMediator mediator, CancellationToken ct) =>
        {
            await mediator.Send(new EnviarARevisionCommand(id), ct);
            return Results.NoContent();
        });
    }
}
