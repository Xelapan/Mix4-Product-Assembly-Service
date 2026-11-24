using MediatR;
using mix4_product_assembly_service.Common.Discovery;

namespace mix4_product_assembly_service.Features.EnsambleCafeteria.ValidarEnsamblePos;

/// <summary><c>POST /api/ensambles/pos/{id}/validar</c>: sin cuerpo; el revisor del destino valida y el ensamble se aplica.</summary>
public class ValidarEnsamblePosEndpoint : IFeatureModule
{
    public void MapRoutes(IEndpointRouteBuilder app)
    {
        app.MapPost("/pos/{id:int}/validar", async (int id, IMediator mediator, CancellationToken ct) =>
            Results.Ok(await mediator.Send(new ValidarEnsamblePosCommand(id), ct)));
    }
}
