using FluentValidation;

namespace mix4_product_assembly_service.Features.EnsambleCafeteria.GuardarResponsable;

public class GuardarResponsableValidator : AbstractValidator<GuardarResponsableCommand>
{
    public GuardarResponsableValidator()
    {
        RuleFor(x => x.IdEnsamblePos)
            .GreaterThan(0)
            .WithMessage("El id del ensamble debe ser mayor que 0.");

        RuleFor(x => (x.CodigoEmpleado ?? string.Empty).Trim())
            .MaximumLength(50)
            .WithMessage("El código de empleado no puede tener más de 50 caracteres.")
            .OverridePropertyName(nameof(GuardarResponsableCommand.CodigoEmpleado));
    }
}
