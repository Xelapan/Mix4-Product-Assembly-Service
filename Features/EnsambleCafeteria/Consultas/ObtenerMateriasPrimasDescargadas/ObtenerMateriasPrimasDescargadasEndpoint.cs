using MediatR;
using Microsoft.AspNetCore.Http;
using mix4_product_assembly_service.Common.Discovery;

namespace mix4_product_assembly_service.Features.EnsambleCafeteria.Consultas.ObtenerMateriasPrimasDescargadas;

/// <summary><c>GET /api/ensambles/pos/{id}/materias-primas</c>: líneas del egreso y total.</summary>
public class ObtenerMateriasPrimasDescargadasEndpoint : IFeatureModule
{
    public void MapRoutes(IEndpointRouteBuilder app)
    {
        app.MapGet("/pos/{id:int}/materias-primas", async (int id, IMediator mediator, CancellationToken ct) =>
            Results.Ok(await mediator.Send(new ObtenerMateriasPrimasDescargadasQuery(id), ct)));
    }
}
