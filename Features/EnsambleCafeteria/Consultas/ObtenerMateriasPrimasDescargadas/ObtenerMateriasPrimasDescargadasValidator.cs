using FluentValidation;

namespace mix4_product_assembly_service.Features.EnsambleCafeteria.Consultas.ObtenerMateriasPrimasDescargadas;

/// <summary>Validación de forma de las materias primas descargadas: el id del ensamble debe ser positivo.</summary>
public class ObtenerMateriasPrimasDescargadasValidator : AbstractValidator<ObtenerMateriasPrimasDescargadasQuery>
{
    public ObtenerMateriasPrimasDescargadasValidator()
    {
        RuleFor(x => x.IdEnsamblePos)
            .GreaterThan(0)
            .WithMessage("El id del ensamble debe ser mayor que 0.");
    }
}
