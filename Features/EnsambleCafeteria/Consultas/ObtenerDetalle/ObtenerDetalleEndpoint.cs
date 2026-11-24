using MediatR;
using Microsoft.AspNetCore.Http;
using mix4_product_assembly_service.Common.Discovery;

namespace mix4_product_assembly_service.Features.EnsambleCafeteria.Consultas.ObtenerDetalle;

/// <summary><c>GET /api/ensambles/pos/{id}</c>: detalle con renglones y opciones.</summary>
public class ObtenerDetalleEndpoint : IFeatureModule
{
    public void MapRoutes(IEndpointRouteBuilder app)
    {
        app.MapGet("/pos/{id:int}", async (int id, IMediator mediator, CancellationToken ct) =>
            Results.Ok(await mediator.Send(new ObtenerDetalleQuery(id), ct)));
    }
}
