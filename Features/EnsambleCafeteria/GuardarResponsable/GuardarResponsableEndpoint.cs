using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using mix4_product_assembly_service.Common.Discovery;

namespace mix4_product_assembly_service.Features.EnsambleCafeteria.GuardarResponsable;

/// <summary>Cuerpo opcional en el enlace: sin cuerpo equivale a quitar al responsable.</summary>
public sealed record GuardarResponsableRequest(string? CodigoEmpleado);

public class GuardarResponsableEndpoint : IFeatureModule
{
    public void MapRoutes(IEndpointRouteBuilder app)
    {
        app.MapPut("/pos/{id:int}/responsable", async (int id, GuardarResponsableRequest? cuerpo, IMediator mediator, CancellationToken ct) =>
        {
            await mediator.Send(new GuardarResponsableCommand(id, cuerpo?.CodigoEmpleado), ct);
            return Results.NoContent();
        });
    }
}
