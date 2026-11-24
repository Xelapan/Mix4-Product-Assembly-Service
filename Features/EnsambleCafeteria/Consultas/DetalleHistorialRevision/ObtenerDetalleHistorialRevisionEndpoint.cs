using FluentValidation;
using MediatR;
using mix4_product_assembly_service.Common.Discovery;

namespace mix4_product_assembly_service.Features.EnsambleCafeteria.Consultas.DetalleHistorialRevision;

/// <summary><c>GET /api/ensambles/pos/revision/historial/{id}</c>: detalle de solo lectura del historial de revisión.</summary>
public class ObtenerDetalleHistorialRevisionEndpoint : IFeatureModule
{
    public void MapRoutes(IEndpointRouteBuilder app)
    {
        app.MapGet("/pos/revision/historial/{id:int}", async (int id, IMediator mediator, CancellationToken ct) =>
            Results.Ok(await mediator.Send(new ObtenerDetalleHistorialRevisionQuery(id), ct)));
    }
}

public class ObtenerDetalleHistorialRevisionValidator : AbstractValidator<ObtenerDetalleHistorialRevisionQuery>
{
    public ObtenerDetalleHistorialRevisionValidator()
    {
        RuleFor(x => x.IdEnsamblePos).GreaterThan(0).WithMessage("El id del ensamble debe ser mayor que 0.");
    }
}
