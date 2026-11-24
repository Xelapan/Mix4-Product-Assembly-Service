using FluentValidation;
using MediatR;
using mix4_product_assembly_service.Common.Discovery;

namespace mix4_product_assembly_service.Features.EnsambleCafeteria.Consultas.DetalleRevision;

/// <summary><c>GET /api/ensambles/pos/revision/{id}</c>: detalle y vista previa para el revisor del destino.</summary>
public class ObtenerDetalleRevisionEndpoint : IFeatureModule
{
    public void MapRoutes(IEndpointRouteBuilder app)
    {
        app.MapGet("/pos/revision/{id:int}", async (int id, IMediator mediator, CancellationToken ct) =>
            Results.Ok(await mediator.Send(new ObtenerDetalleRevisionQuery(id), ct)));
    }
}

public class ObtenerDetalleRevisionValidator : AbstractValidator<ObtenerDetalleRevisionQuery>
{
    public ObtenerDetalleRevisionValidator()
    {
        RuleFor(x => x.IdEnsamblePos).GreaterThan(0).WithMessage("El id del ensamble debe ser mayor que 0.");
    }
}
