using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using mix4_product_assembly_service.Common.Discovery;

namespace mix4_product_assembly_service.Features.EnsambleCafeteria.CambiarEncabezado;

public class CambiarEncabezadoEndpoint : IFeatureModule
{
    public void MapRoutes(IEndpointRouteBuilder app)
    {
        app.MapPut("/pos/{id:int}/encabezado", async (int id, CambiarEncabezadoRequest request, IMediator mediator) =>
        {
            var command = new CambiarEncabezadoCommand(id, request.IdMotivo, request.Observaciones, request.IdDestino);
            await mediator.Send(command);
            return Results.NoContent();
        });
    }
}

public sealed record CambiarEncabezadoRequest(int? IdMotivo, string? Observaciones, int? IdDestino);
