using FluentValidation;

namespace mix4_product_assembly_service.Features.EnsambleCafeteria.EnviarARevision;

public class EnviarARevisionValidator : AbstractValidator<EnviarARevisionCommand>
{
    public EnviarARevisionValidator()
    {
        RuleFor(x => x.IdEnsamblePos)
            .GreaterThan(0)
            .WithMessage("El id del ensamble debe ser mayor que 0.");
    }
}
