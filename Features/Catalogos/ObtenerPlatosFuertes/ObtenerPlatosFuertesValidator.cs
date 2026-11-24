using FluentValidation;

namespace mix4_product_assembly_service.Features.Catalogos.ObtenerPlatosFuertes;

public class ObtenerPlatosFuertesValidator : AbstractValidator<ObtenerPlatosFuertesQuery>
{
    public const int LargoMaximoBuscar = 100;

    public ObtenerPlatosFuertesValidator()
    {
        RuleFor(x => x.Buscar)
            .Must(buscar => buscar!.Trim().Length <= LargoMaximoBuscar)
            .When(x => x.Buscar is not null)
            .WithMessage($"El texto de búsqueda no puede superar los {LargoMaximoBuscar} caracteres.");
    }
}
