using MediatR;
using mix4_product_assembly_service.Common.Discovery;

namespace mix4_product_assembly_service.Features.EnsambleCafeteria.RechazarEnsamblePos;

/// <summary>Cuerpo de rechazar; opcional en el enlace para que un cuerpo ausente falle en la validación (400).</summary>
public sealed record RechazarEnsamblePosRequest(string? Motivo);

/// <summary><c>POST /api/ensambles/pos/{id}/rechazar</c> con <c>{ "motivo": "..." }</c>; responde 204.</summary>
public class RechazarEnsamblePosEndpoint : IFeatureModule
{
    public void MapRoutes(IEndpointRouteBuilder app)
    {
        app.MapPost("/pos/{id:int}/rechazar", async (int id, RechazarEnsamblePosRequest? cuerpo, IMediator mediator, CancellationToken ct) =>
        {
            await mediator.Send(new RechazarEnsamblePosCommand(id, cuerpo?.Motivo), ct);
            return Results.NoContent();
        });
    }
}
