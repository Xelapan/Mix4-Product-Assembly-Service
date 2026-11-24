using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using mix4_product_assembly_service.Common.Discovery;
using mix4_product_assembly_service.Features.EnsambleCafeteria.Comun;

namespace mix4_product_assembly_service.Features.EnsambleCafeteria.AgregarRenglon;

public class AgregarRenglonEndpoint : IFeatureModule
{
    public void MapRoutes(IEndpointRouteBuilder app)
    {
        app.MapPost("/pos/{id:int}/renglones", async (int id, AgregarRenglonRequest request, IMediator mediator) =>
        {
            var command = new AgregarRenglonCommand(id, request.IdPlatillo, request.Cantidad, request.Opciones ?? []);
            var idRenglon = await mediator.Send(command);
            return Results.Ok(new { idRenglon });
        });
    }
}

public sealed record AgregarRenglonRequest(
    int IdPlatillo,
    decimal Cantidad,
    List<OpcionEntradaDto>? Opciones);
