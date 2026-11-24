using MediatR;
using mix4_product_assembly_service.Common.Discovery;

namespace mix4_product_assembly_service.Features.EnsambleCafeteria.Consultas.ListarHistorialRevision;

/// <summary><c>GET /api/ensambles/pos/revision/historial</c>: historial paginado para el revisor del destino.</summary>
public class ListarHistorialRevisionEndpoint : IFeatureModule
{
    public void MapRoutes(IEndpointRouteBuilder app)
    {
        app.MapGet("/pos/revision/historial", async (
            [AsParameters] ListarHistorialRevisionQuery query, IMediator mediator, CancellationToken ct) =>
            Results.Ok(await mediator.Send(query, ct)));
    }
}
