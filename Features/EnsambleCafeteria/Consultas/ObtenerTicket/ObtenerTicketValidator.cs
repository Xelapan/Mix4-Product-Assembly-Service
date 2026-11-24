using FluentValidation;

namespace mix4_product_assembly_service.Features.EnsambleCafeteria.Consultas.ObtenerTicket;

/// <summary>Validación de forma del ticket: el id del ensamble debe ser positivo.</summary>
public class ObtenerTicketValidator : AbstractValidator<ObtenerTicketQuery>
{
    public ObtenerTicketValidator()
    {
        RuleFor(x => x.IdEnsamblePos)
            .GreaterThan(0)
            .WithMessage("El id del ensamble debe ser mayor que 0.");
    }
}
