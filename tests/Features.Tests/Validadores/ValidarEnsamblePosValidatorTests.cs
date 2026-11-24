using FluentValidation.TestHelper;
using mix4_product_assembly_service.Features.EnsambleCafeteria.ValidarEnsamblePos;
using Xunit;

namespace Features.Tests.Validadores;

public class ValidarEnsamblePosValidatorTests
{
    private readonly ValidarEnsamblePosValidator _validator = new();

    [Fact]
    public void Un_id_positivo_es_valido()
    {
        _validator.TestValidate(new ValidarEnsamblePosCommand(1)).ShouldNotHaveAnyValidationErrors();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void Un_id_menor_o_igual_a_cero_es_un_error_de_forma(int id)
    {
        _validator.TestValidate(new ValidarEnsamblePosCommand(id))
            .ShouldHaveValidationErrorFor(x => x.IdEnsamblePos);
    }
}
