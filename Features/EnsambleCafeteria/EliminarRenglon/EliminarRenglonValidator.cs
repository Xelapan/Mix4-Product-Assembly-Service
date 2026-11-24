using FluentValidation;

namespace mix4_product_assembly_service.Features.EnsambleCafeteria.EliminarRenglon;

public class EliminarRenglonValidator : AbstractValidator<EliminarRenglonCommand>
{
    public EliminarRenglonValidator()
    {
        RuleFor(x => x.IdEnsamblePos)
            .GreaterThan(0)
            .WithMessage("El id del ensamble debe ser mayor que 0.");

        RuleFor(x => x.IdRenglon)
            .GreaterThan(0)
            .WithMessage("El id del renglón debe ser mayor que 0.");
    }
}
