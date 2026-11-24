using FluentValidation;

namespace mix4_product_assembly_service.Features.EnsambleCafeteria.Comun;

public class OpcionEntradaValidator : AbstractValidator<OpcionEntradaDto>
{
    public OpcionEntradaValidator()
    {
        RuleFor(o => o.IdOpcionTipo)
            .NotEmpty()
            .MaximumLength(36)
            .WithMessage("El id de tipo de opción no puede ser vacío ni mayor a 36 caracteres.");

        RuleFor(o => o.IdArticulo)
            .GreaterThan(0)
            .WithMessage("El id del artículo de opción debe ser mayor que 0.");
    }
}
