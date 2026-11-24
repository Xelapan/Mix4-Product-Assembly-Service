using FluentValidation.TestHelper;
using mix4_product_assembly_service.Features.EnsambleCafeteria.CrearEnsamblePos;
using Xunit;

namespace Features.Tests.Validadores;

public class CrearEnsamblePosValidatorTests
{
    private readonly CrearEnsamblePosValidator _validator = new();

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(-100)]
    public void Validar_IdBodegaInvalido_TieneError(int idBodega)
    {
        var command = new CrearEnsamblePosCommand(idBodega);
        var result = _validator.TestValidate(command);
        result.ShouldHaveValidationErrorFor(c => c.IdBodega);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(59)]
    [InlineData(269)]
    public void Validar_IdBodegaValido_NoTieneError(int idBodega)
    {
        var command = new CrearEnsamblePosCommand(idBodega);
        var result = _validator.TestValidate(command);
        result.ShouldNotHaveValidationErrorFor(c => c.IdBodega);
    }
}
