using FluentValidation;

namespace mix4_product_assembly_service.Features.EnsambleCafeteria.CrearEnsamblePos;

public class CrearEnsamblePosValidator : AbstractValidator<CrearEnsamblePosCommand>
{
    public CrearEnsamblePosValidator()
    {
        RuleFor(c => c.IdBodega)
            .GreaterThan(0)
            .WithMessage("La bodega debe ser mayor que 0.");

        RuleFor(c => (c.CodigoEmpleado ?? string.Empty).Trim())
            .MaximumLength(50)
            .WithMessage("El código de empleado no puede tener más de 50 caracteres.")
            .OverridePropertyName(nameof(CrearEnsamblePosCommand.CodigoEmpleado));
    }
}
