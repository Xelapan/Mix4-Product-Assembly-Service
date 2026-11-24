using FluentValidation;

namespace mix4_product_assembly_service.Features.Catalogos.ObtenerOpcionesPlatillo;

public class ObtenerOpcionesPlatilloValidator : AbstractValidator<ObtenerOpcionesPlatilloQuery>
{
    public ObtenerOpcionesPlatilloValidator()
    {
        RuleFor(x => x.IdPlatillo)
            .GreaterThan(0)
            .WithMessage("El id del platillo debe ser mayor a cero.");
    }
}
