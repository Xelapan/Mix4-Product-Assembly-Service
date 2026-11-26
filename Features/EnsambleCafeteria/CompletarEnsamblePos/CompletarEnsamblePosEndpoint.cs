using MediatR;
using mix4_product_assembly_service.Common.Discovery;

namespace mix4_product_assembly_service.Features.EnsambleCafeteria.CompletarEnsamblePos;

public sealed record CompletarEnsamblePosRequest(string? CodigoEmpleado);

/// <summary><c>POST /api/ensambles/pos/{id}/completar</c>: bloquea el borrador por falta de existencias asignando el responsable.</summary>
public class CompletarEnsamblePosEndpoint : IFeatureModule
{
    public void MapRoutes(IEndpointRouteBuilder app)
    {
        app.MapPost("/pos/{id:int}/completar", async (int id, CompletarEnsamblePosRequest? cuerpo, IMediator mediator, CancellationToken ct) =>
        {
            await mediator.Send(new CompletarEnsamblePosCommand(id, cuerpo?.CodigoEmpleado), ct);
            return Results.NoContent();
        });
    }
}
