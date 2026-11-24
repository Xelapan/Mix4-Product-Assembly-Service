using FluentValidation;

namespace mix4_product_assembly_service.Features.EnsambleCafeteria.ValidarEnsamblePos;

public class ValidarEnsamblePosValidator : AbstractValidator<ValidarEnsamblePosCommand>
{
    public ValidarEnsamblePosValidator()
    {
        RuleFor(x => x.IdEnsamblePos)
            .GreaterThan(0)
            .WithMessage("El id del ensamble debe ser mayor que 0.");
    }
}
