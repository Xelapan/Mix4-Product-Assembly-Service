using MediatR;
using mix4_product_assembly_service.Common.Discovery;

namespace mix4_product_assembly_service.Features.EnsambleCafeteria.Consultas.ListarPorRevisar;

/// <summary><c>GET /api/ensambles/pos/revision</c>: los pendientes de revisión de los destinos del usuario.</summary>
public class ListarPorRevisarEndpoint : IFeatureModule
{
    public void MapRoutes(IEndpointRouteBuilder app)
    {
        app.MapGet("/pos/revision", async (IMediator mediator, CancellationToken ct) =>
            Results.Ok(await mediator.Send(new ListarPorRevisarQuery(), ct)));
    }
}
