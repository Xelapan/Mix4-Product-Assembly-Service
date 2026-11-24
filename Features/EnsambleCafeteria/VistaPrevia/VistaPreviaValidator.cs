using FluentValidation;
using mix4_product_assembly_service.Features.EnsambleCafeteria.Comun;

namespace mix4_product_assembly_service.Features.EnsambleCafeteria.VistaPrevia;

/// <summary>Valida la forma de la solicitud; las reglas del renglón (opciones permitidas, etc.) son del dominio.</summary>
public class VistaPreviaValidator : AbstractValidator<VistaPreviaQuery>
{
    public VistaPreviaValidator()
    {
        RuleFor(x => x.IdEnsamblePos)
            .GreaterThan(0)
            .WithMessage("El id del ensamble debe ser mayor que 0.");

        RuleFor(x => x.IdRenglonEditado)
            .GreaterThan(0)
            .When(x => x.IdRenglonEditado.HasValue)
            .WithMessage("El id del renglón editado debe ser mayor que 0.");

        RuleFor(x => x.Renglon)
            .NotNull()
            .When(x => x.IdRenglonEditado.HasValue)
            .WithMessage("Al editar un renglón debe enviar el renglón en captura.");

        RuleFor(x => x.Renglon!)
            .SetValidator(new RenglonEnCapturaValidator())
            .When(x => x.Renglon is not null);
    }
}

public class RenglonEnCapturaValidator : AbstractValidator<RenglonEnCapturaDto>
{
    public RenglonEnCapturaValidator()
    {
        RuleFor(x => x.IdPlatillo)
            .GreaterThan(0)
            .WithMessage("El platillo debe ser válido (mayor que 0).");

        RuleFor(x => x.Cantidad)
            .GreaterThan(0)
            .WithMessage("La cantidad debe ser mayor que 0.");

        RuleFor(x => x.Opciones)
            .NotNull()
            .WithMessage("La lista de opciones no puede ser nula.");

        RuleForEach(x => x.Opciones)
            .SetValidator(new OpcionEntradaValidator())
            .When(x => x.Opciones != null);
    }
}
