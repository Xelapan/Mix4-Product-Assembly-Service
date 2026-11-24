using FluentValidation;

namespace mix4_product_assembly_service.Features.EnsambleCafeteria.EliminarEnsamblePos;

public class EliminarEnsamblePosValidator : AbstractValidator<EliminarEnsamblePosCommand>
{
    public EliminarEnsamblePosValidator()
    {
        RuleFor(x => x.IdEnsamblePos)
            .GreaterThan(0)
            .WithMessage("El id del ensamble debe ser mayor que 0.");
    }
}
