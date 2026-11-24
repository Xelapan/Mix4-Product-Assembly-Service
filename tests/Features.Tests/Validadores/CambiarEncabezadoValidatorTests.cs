using FluentValidation.TestHelper;
using mix4_product_assembly_service.Features.EnsambleCafeteria.CambiarEncabezado;
using Xunit;

namespace Features.Tests.Validadores;

public class CambiarEncabezadoValidatorTests
{
    private readonly CambiarEncabezadoValidator _validator = new();

    [Theory]
    [InlineData(43)]
    [InlineData(46)]
    [InlineData(1116)]
    [InlineData(44)]    // de forma es válido: que esté permitido lo decide la configuración (422)
    [InlineData(1)]
    [InlineData(null)]
    public void Validar_MotivoValido_NoTieneError(int? idMotivo)
    {
        var command = new CambiarEncabezadoCommand(1, idMotivo, "Notas", 70373);
        var result = _validator.TestValidate(command);
        result.ShouldNotHaveValidationErrorFor(c => c.IdMotivo);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Validar_MotivoInvalido_TieneError(int idMotivo)
    {
        var command = new CambiarEncabezadoCommand(1, idMotivo, "Notas", 70373);
        var result = _validator.TestValidate(command);
        result.ShouldHaveValidationErrorFor(c => c.IdMotivo);
    }

    [Fact]
    public void Validar_ObservacionesHasta500Caracteres_NoTieneError()
    {
        var command = new CambiarEncabezadoCommand(1, 43, new string('A', 500), 70373);
        var result = _validator.TestValidate(command);
        result.ShouldNotHaveValidationErrorFor(c => c.Observaciones);
    }

    [Fact]
    public void Validar_ObservacionesMasDe500Caracteres_TieneError()
    {
        var command = new CambiarEncabezadoCommand(1, 43, new string('A', 501), 70373);
        var result = _validator.TestValidate(command);
        result.ShouldHaveValidationErrorFor(c => c.Observaciones);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(70373)]
    [InlineData(null)]
    public void Validar_DestinoValido_NoTieneError(int? idDestino)
    {
        var command = new CambiarEncabezadoCommand(1, 43, "Notas", idDestino);
        var result = _validator.TestValidate(command);
        result.ShouldNotHaveValidationErrorFor(c => c.IdDestino);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Validar_DestinoInvalido_TieneError(int idDestino)
    {
        var command = new CambiarEncabezadoCommand(1, 43, "Notas", idDestino);
        var result = _validator.TestValidate(command);
        result.ShouldHaveValidationErrorFor(c => c.IdDestino);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void Validar_IdEnsamblePosInvalido_TieneError(int idEnsamblePos)
    {
        var command = new CambiarEncabezadoCommand(idEnsamblePos, 43, "Notas", 70373);
        var result = _validator.TestValidate(command);
        result.ShouldHaveValidationErrorFor(c => c.IdEnsamblePos);
    }
}
