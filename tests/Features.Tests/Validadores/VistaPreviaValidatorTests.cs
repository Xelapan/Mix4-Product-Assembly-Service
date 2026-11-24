using FluentValidation.TestHelper;
using mix4_product_assembly_service.Features.EnsambleCafeteria.Comun;
using mix4_product_assembly_service.Features.EnsambleCafeteria.VistaPrevia;
using Xunit;

namespace Features.Tests.Validadores;

/// <summary>Forma de la solicitud de vista previa.</summary>
public class VistaPreviaValidatorTests
{
    private readonly VistaPreviaValidator _validator = new();

    private static RenglonEnCapturaDto RenglonValido() =>
        new(6508, 2m, [new OpcionEntradaDto("GUARNICION_1", 6540)]);

    [Fact]
    public void SoloEnsamblePos_EsValido()
    {
        _validator.TestValidate(new VistaPreviaQuery(1053, null, null)).ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void RenglonYRenglonEditadoValidos_EsValido()
    {
        _validator.TestValidate(new VistaPreviaQuery(1053, RenglonValido(), 7)).ShouldNotHaveAnyValidationErrors();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void IdEnsamblePosNoPositivo_TieneError(int idEnsamblePos)
    {
        _validator.TestValidate(new VistaPreviaQuery(idEnsamblePos, null, null))
            .ShouldHaveValidationErrorFor(q => q.IdEnsamblePos);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-3)]
    public void IdRenglonEditadoNoPositivo_TieneError(int idRenglonEditado)
    {
        _validator.TestValidate(new VistaPreviaQuery(1053, RenglonValido(), idRenglonEditado))
            .ShouldHaveValidationErrorFor(q => q.IdRenglonEditado);
    }

    [Fact]
    public void IdRenglonEditadoSinRenglon_TieneError()
    {
        _validator.TestValidate(new VistaPreviaQuery(1053, null, 7))
            .ShouldHaveValidationErrorFor(q => q.Renglon);
    }

    [Fact]
    public void SinRenglonEditado_ElRenglonEsOpcional()
    {
        _validator.TestValidate(new VistaPreviaQuery(1053, null, null))
            .ShouldNotHaveValidationErrorFor(q => q.Renglon);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Renglon_IdPlatilloNoPositivo_TieneError(int idPlatillo)
    {
        var query = new VistaPreviaQuery(1053, RenglonValido() with { IdPlatillo = idPlatillo }, null);

        _validator.TestValidate(query).ShouldHaveValidationErrorFor("Renglon.IdPlatillo");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-0.5)]
    public void Renglon_CantidadNoPositiva_TieneError(decimal cantidad)
    {
        var query = new VistaPreviaQuery(1053, RenglonValido() with { Cantidad = cantidad }, null);

        _validator.TestValidate(query).ShouldHaveValidationErrorFor("Renglon.Cantidad");
    }

    [Fact]
    public void Renglon_OpcionesNull_TieneError()
    {
        var query = new VistaPreviaQuery(1053, RenglonValido() with { Opciones = null! }, null);

        _validator.TestValidate(query).ShouldHaveValidationErrorFor("Renglon.Opciones");
    }

    [Fact]
    public void Renglon_SinOpciones_EsValido()
    {
        var query = new VistaPreviaQuery(1053, RenglonValido() with { Opciones = [] }, null);

        _validator.TestValidate(query).ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Renglon_OpcionSinTipo_TieneError()
    {
        var query = new VistaPreviaQuery(1053, RenglonValido() with { Opciones = [new OpcionEntradaDto("", 6540)] }, null);

        _validator.TestValidate(query).ShouldHaveValidationErrorFor("Renglon.Opciones[0].IdOpcionTipo");
    }

    [Fact]
    public void Renglon_OpcionConArticuloNoPositivo_TieneError()
    {
        var query = new VistaPreviaQuery(1053, RenglonValido() with { Opciones = [new OpcionEntradaDto("BEBIDA", 0)] }, null);

        _validator.TestValidate(query).ShouldHaveValidationErrorFor("Renglon.Opciones[0].IdArticulo");
    }
}
