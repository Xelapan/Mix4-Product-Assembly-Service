using FluentValidation;
using mix4_product_assembly_service.Features.EnsambleCafeteria.Comun;

namespace mix4_product_assembly_service.Features.EnsambleCafeteria.EditarRenglon;

public class EditarRenglonValidator : AbstractValidator<EditarRenglonCommand>
{
    public EditarRenglonValidator()
    {
        RuleFor(x => x.IdEnsamblePos)
            .GreaterThan(0)
            .WithMessage("El id del ensamble debe ser mayor que 0.");

        RuleFor(x => x.IdRenglon)
            .GreaterThan(0)
            .WithMessage("El renglón debe ser válido (mayor que 0).");

        RuleFor(x => x.IdPlatillo)
            .GreaterThan(0)
            .WithMessage("El platillo debe ser válido (mayor que 0).");

        RuleFor(x => x.Cantidad)
            .GreaterThan(0)
            .WithMessage("La cantidad debe ser mayor que 0.");

        RuleFor(x => x.Opciones)
            .NotNull()
            .WithMessage("La lista de opciones no puede ser nula.");

        RuleForEach(x => x.Opciones)
            .SetValidator(new OpcionEntradaValidator())
            .When(x => x.Opciones != null);
    }
}
