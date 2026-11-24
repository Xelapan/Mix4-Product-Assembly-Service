using FluentValidation;

namespace mix4_product_assembly_service.Features.EnsambleCafeteria.Consultas.ObtenerDetalle;

/// <summary>Validación de forma del detalle: el id del ensamble debe ser positivo.</summary>
public class ObtenerDetalleValidator : AbstractValidator<ObtenerDetalleQuery>
{
    public ObtenerDetalleValidator()
    {
        RuleFor(x => x.IdEnsamblePos)
            .GreaterThan(0)
            .WithMessage("El id del ensamble debe ser mayor que 0.");
    }
}
