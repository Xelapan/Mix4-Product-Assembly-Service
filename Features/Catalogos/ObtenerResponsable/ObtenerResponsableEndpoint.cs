using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using mix4_product_assembly_service.Common.Discovery;

namespace mix4_product_assembly_service.Features.Catalogos.ObtenerResponsable;

/// <summary>
/// Cuerpo de la consulta. El código de empleado viaja aquí y no en la ruta para que no quede en los registros de peticiones; es
/// opcional en el enlace para que un cuerpo ausente falle en la validación (400).
/// </summary>
public sealed record ObtenerResponsableRequest(string? CodigoEmpleado);

public class ObtenerResponsableEndpoint : IFeatureModule
{
    public void MapRoutes(IEndpointRouteBuilder app)
    {
        app.MapPost("/catalogos/responsables", async (ObtenerResponsableRequest? cuerpo, IMediator mediator, CancellationToken ct) =>
        {
            var resultado = await mediator.Send(new ObtenerResponsableQuery(cuerpo?.CodigoEmpleado ?? string.Empty), ct);
            return Results.Ok(resultado);
        });
    }
}