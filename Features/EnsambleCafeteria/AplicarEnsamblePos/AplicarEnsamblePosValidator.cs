using FluentValidation;

namespace mix4_product_assembly_service.Features.EnsambleCafeteria.AplicarEnsamblePos;

public class AplicarEnsamblePosValidator : AbstractValidator<AplicarEnsamblePosCommand>
{
    public AplicarEnsamblePosValidator()
    {
        RuleFor(x => x.IdEnsamblePos)
            .GreaterThan(0)
            .WithMessage("El id del ensamble debe ser mayor que 0.");

        RuleFor(x => (x.CodigoEmpleado ?? string.Empty).Trim())
            .MaximumLength(50)
            .WithMessage("El código de empleado no puede tener más de 50 caracteres.")
            .When(x => !string.IsNullOrWhiteSpace(x.CodigoEmpleado))
            .OverridePropertyName(nameof(AplicarEnsamblePosCommand.CodigoEmpleado));
    }
}
