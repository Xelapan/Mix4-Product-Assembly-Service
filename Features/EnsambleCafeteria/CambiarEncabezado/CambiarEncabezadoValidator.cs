using FluentValidation;

namespace mix4_product_assembly_service.Features.EnsambleCafeteria.CambiarEncabezado;

public class CambiarEncabezadoValidator : AbstractValidator<CambiarEncabezadoCommand>
{
    public CambiarEncabezadoValidator()
    {
        RuleFor(x => x.IdEnsamblePos)
            .GreaterThan(0)
            .WithMessage("El id del ensamble debe ser mayor que 0.");

        RuleFor(x => x.IdMotivo)
            .GreaterThan(0)
            .When(x => x.IdMotivo.HasValue)
            .WithMessage("El motivo debe ser mayor que 0.");

        RuleFor(x => x.Observaciones)
            .MaximumLength(500)
            .WithMessage("Las observaciones no pueden exceder 500 caracteres.");

        RuleFor(x => x.IdDestino)
            .GreaterThan(0)
            .When(x => x.IdDestino.HasValue)
            .WithMessage("La bodega destino debe ser mayor que 0.");
    }
}
