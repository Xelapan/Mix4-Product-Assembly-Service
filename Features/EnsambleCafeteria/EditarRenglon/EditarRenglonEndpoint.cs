using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using mix4_product_assembly_service.Common.Discovery;
using mix4_product_assembly_service.Features.EnsambleCafeteria.Comun;

namespace mix4_product_assembly_service.Features.EnsambleCafeteria.EditarRenglon;

public class EditarRenglonEndpoint : IFeatureModule
{
    public void MapRoutes(IEndpointRouteBuilder app)
    {
        app.MapPut("/pos/{id:int}/renglones/{idRenglon:int}", async (
            int id,
            int idRenglon,
            EditarRenglonRequest request,
            IMediator mediator) =>
        {
            var command = new EditarRenglonCommand(id, idRenglon, request.IdPlatillo, request.Cantidad, request.Opciones ?? []);
            var idResultante = await mediator.Send(command);
            return Results.Ok(new { idRenglon = idResultante });
        });
    }
}

public sealed record EditarRenglonRequest(
    int IdPlatillo,
    decimal Cantidad,
    List<OpcionEntradaDto>? Opciones);
