using MediatR;
using mix4_product_assembly_service.Common.Discovery;

namespace mix4_product_assembly_service.Features.EnsambleCafeteria.VistaPrevia;

public class VistaPreviaEndpoint : IFeatureModule
{
    public void MapRoutes(IEndpointRouteBuilder app)
    {
        app.MapPost("/pos/{id:int}/vista-previa", async (int id, VistaPreviaRequest? request, IMediator mediator) =>
        {
            var query = new VistaPreviaQuery(id, request?.Renglon, request?.IdRenglonEditado);
            return Results.Ok(await mediator.Send(query));
        });
    }
}

/// <summary>Cuerpo de la solicitud; ambos campos son opcionales (sin ellos: solo el ensamble).</summary>
public sealed record VistaPreviaRequest(
    RenglonEnCapturaDto? Renglon,
    int? IdRenglonEditado);
