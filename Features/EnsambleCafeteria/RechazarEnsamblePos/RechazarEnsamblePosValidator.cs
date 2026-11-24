using FluentValidation;

namespace mix4_product_assembly_service.Features.EnsambleCafeteria.RechazarEnsamblePos;

/// <summary>Solo la forma: que haya motivo y quepa en 500 caracteres. Quién puede rechazar y en qué estado es negocio.</summary>
public class RechazarEnsamblePosValidator : AbstractValidator<RechazarEnsamblePosCommand>
{
    public RechazarEnsamblePosValidator()
    {
        RuleFor(x => x.IdEnsamblePos)
            .GreaterThan(0)
            .WithMessage("El id del ensamble debe ser mayor que 0.");

        RuleFor(x => (x.Motivo ?? string.Empty).Trim())
            .NotEmpty()
            .WithMessage("Debe indicar el motivo del rechazo.")
            .MaximumLength(500)
            .WithMessage("El motivo del rechazo no puede tener más de 500 caracteres.")
            .OverridePropertyName(nameof(RechazarEnsamblePosCommand.Motivo));
    }
}
