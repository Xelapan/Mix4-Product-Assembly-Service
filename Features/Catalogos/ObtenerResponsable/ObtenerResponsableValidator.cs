using FluentValidation;

namespace mix4_product_assembly_service.Features.Catalogos.ObtenerResponsable;

public class ObtenerResponsableValidator : AbstractValidator<ObtenerResponsableQuery>
{
    public ObtenerResponsableValidator()
    {
        RuleFor(x => (x.CodigoEmpleado ?? string.Empty).Trim())
            .NotEmpty()
            .WithMessage("El código de empleado es obligatorio.")
            .MaximumLength(50)
            .WithMessage("El código de empleado no puede tener más de 50 caracteres.")
            .OverridePropertyName(nameof(ObtenerResponsableQuery.CodigoEmpleado));
    }
}
