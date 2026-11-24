using FluentValidation.TestHelper;
using mix4_product_assembly_service.Features.EnsambleCafeteria.AgregarRenglon;
using mix4_product_assembly_service.Features.EnsambleCafeteria.Comun;
using mix4_product_assembly_service.Features.EnsambleCafeteria.EditarRenglon;
using Xunit;

namespace Features.Tests.Validadores;

public class RenglonValidatorTests
{
    private readonly AgregarRenglonValidator _agregarValidator = new();
    private readonly EditarRenglonValidator _editarValidator = new();

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Agregar_IdPlatilloInvalido_TieneError(int idPlatillo)
    {
        var command = new AgregarRenglonCommand(1, idPlatillo, 1m, []);
        var result = _agregarValidator.TestValidate(command);
        result.ShouldHaveValidationErrorFor(c => c.IdPlatillo);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-0.5)]
    [InlineData(-5)]
    public void Agregar_CantidadInvalida_TieneError(decimal cantidad)
    {
        var command = new AgregarRenglonCommand(1, 15709, cantidad, []);
        var result = _agregarValidator.TestValidate(command);
        result.ShouldHaveValidationErrorFor(c => c.Cantidad);
    }

    [Fact]
    public void Agregar_OpcionesNull_TieneError()
    {
        var command = new AgregarRenglonCommand(1, 15709, 1m, null!);
        var result = _agregarValidator.TestValidate(command);
        result.ShouldHaveValidationErrorFor(c => c.Opciones);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Agregar_OpcionIdOpcionTipoVacio_TieneError(string tipo)
    {
        var command = new AgregarRenglonCommand(1, 15709, 1m, [new OpcionEntradaDto(tipo, 6469)]);
        var result = _agregarValidator.TestValidate(command);
        result.ShouldHaveValidationErrorFor("Opciones[0].IdOpcionTipo");
    }

    [Fact]
    public void Agregar_OpcionIdOpcionTipoMayorA36_TieneError()
    {
        var command = new AgregarRenglonCommand(1, 15709, 1m, [new OpcionEntradaDto(new string('X', 37), 6469)]);
        var result = _agregarValidator.TestValidate(command);
        result.ShouldHaveValidationErrorFor("Opciones[0].IdOpcionTipo");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Agregar_OpcionIdArticuloInvalido_TieneError(int idArticulo)
    {
        var command = new AgregarRenglonCommand(1, 15709, 1m, [new OpcionEntradaDto("tipo-1", idArticulo)]);
        var result = _agregarValidator.TestValidate(command);
        result.ShouldHaveValidationErrorFor("Opciones[0].IdArticulo");
    }

    [Fact]
    public void Agregar_RenglonValido_NoTieneError()
    {
        var command = new AgregarRenglonCommand(1, 15709, 2.5m, [
            new OpcionEntradaDto("tipo-1", 6469),
            new OpcionEntradaDto("tipo-2", 18182)
        ]);
        var result = _agregarValidator.TestValidate(command);
        result.ShouldNotHaveAnyValidationErrors();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Editar_IdRenglonInvalido_TieneError(int idRenglon)
    {
        var command = new EditarRenglonCommand(1, idRenglon, 15709, 1m, []);
        var result = _editarValidator.TestValidate(command);
        result.ShouldHaveValidationErrorFor(c => c.IdRenglon);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Editar_IdPlatilloInvalido_TieneError(int idPlatillo)
    {
        var command = new EditarRenglonCommand(1, 1, idPlatillo, 1m, []);
        var result = _editarValidator.TestValidate(command);
        result.ShouldHaveValidationErrorFor(c => c.IdPlatillo);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Editar_CantidadInvalida_TieneError(decimal cantidad)
    {
        var command = new EditarRenglonCommand(1, 1, 15709, cantidad, []);
        var result = _editarValidator.TestValidate(command);
        result.ShouldHaveValidationErrorFor(c => c.Cantidad);
    }

    [Fact]
    public void Editar_RenglonValido_NoTieneError()
    {
        var command = new EditarRenglonCommand(1, 1, 15709, 3m, [
            new OpcionEntradaDto("tipo-1", 6469)
        ]);
        var result = _editarValidator.TestValidate(command);
        result.ShouldNotHaveAnyValidationErrors();
    }
}
