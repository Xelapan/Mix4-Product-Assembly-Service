using MediatR;
using Microsoft.AspNetCore.Http;
using mix4_product_assembly_service.Common.Discovery;

namespace mix4_product_assembly_service.Features.EnsambleCafeteria.Consultas.ListarEnsamblesPos;

/// <summary><c>GET /api/ensambles/pos</c>: listado paginado con filtros.</summary>
public class ListarEnsamblesPosEndpoint : IFeatureModule
{
    public void MapRoutes(IEndpointRouteBuilder app)
    {
        app.MapGet("/pos", async ([AsParameters] ListarEnsamblesPosQuery query, IMediator mediator, CancellationToken ct) =>
            Results.Ok(await mediator.Send(query, ct)));
    }
}
