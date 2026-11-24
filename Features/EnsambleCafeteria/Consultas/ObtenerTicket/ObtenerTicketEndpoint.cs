using MediatR;
using Microsoft.AspNetCore.Http;
using mix4_product_assembly_service.Common.Discovery;

namespace mix4_product_assembly_service.Features.EnsambleCafeteria.Consultas.ObtenerTicket;

/// <summary><c>GET /api/ensambles/pos/{id}/ticket</c>: líneas de texto del ticket de un ensamble aplicado o en borrador.</summary>
public class ObtenerTicketEndpoint : IFeatureModule
{
    public void MapRoutes(IEndpointRouteBuilder app)
    {
        app.MapGet("/pos/{id:int}/ticket", async (int id, IMediator mediator, CancellationToken ct) =>
            Results.Ok(await mediator.Send(new ObtenerTicketQuery(id), ct)));
    }
}
