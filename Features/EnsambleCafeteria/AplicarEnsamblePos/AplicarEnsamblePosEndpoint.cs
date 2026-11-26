using MediatR;
using mix4_product_assembly_service.Common.Discovery;

namespace mix4_product_assembly_service.Features.EnsambleCafeteria.AplicarEnsamblePos;

public sealed record AplicarEnsamblePosRequest(string? CodigoEmpleado);

/// <summary><c>POST /api/ensambles/pos/{id}/aplicar</c>: el operario aplica el ensamble asignando el responsable.</summary>
public class AplicarEnsamblePosEndpoint : IFeatureModule
{
    public void MapRoutes(IEndpointRouteBuilder app)
    {
        app.MapPost("/pos/{id:int}/aplicar", async (int id, AplicarEnsamblePosRequest? cuerpo, IMediator mediator, CancellationToken ct) =>
            Results.Ok(await mediator.Send(new AplicarEnsamblePosCommand(id, cuerpo?.CodigoEmpleado), ct)));
    }
}
