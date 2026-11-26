using FluentValidation;

namespace mix4_product_assembly_service.Features.EnsambleCafeteria.CompletarEnsamblePos;

public class CompletarEnsamblePosValidator : AbstractValidator<CompletarEnsamblePosCommand>
{
    public CompletarEnsamblePosValidator()
    {
        RuleFor(x => x.IdEnsamblePos)
            .GreaterThan(0)
            .WithMessage("El id del ensamble debe ser mayor que 0.");

        RuleFor(x => (x.CodigoEmpleado ?? string.Empty).Trim())
            .NotEmpty()
            .WithMessage("Debe indicar el código de empleado del responsable para completar.")
            .MaximumLength(50)
            .WithMessage("El código de empleado no puede tener más de 50 caracteres.")
            .OverridePropertyName(nameof(CompletarEnsamblePosCommand.CodigoEmpleado));
    }
}
