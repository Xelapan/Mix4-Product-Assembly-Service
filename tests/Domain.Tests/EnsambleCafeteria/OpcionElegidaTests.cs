using mix4_product_assembly_service.Domain.Comun;
using mix4_product_assembly_service.Domain.EnsamblePos;
using Shouldly;
using Xunit;

namespace Domain.Tests.EnsambleCafeteria;

public class OpcionElegidaTests
{
    [Fact]
    public void IdOpcionTipo_SeNormalizaAMayusculasYSinEspacios()
    {
        var opcion = new OpcionElegida("  bebida  ", 6584);
        opcion.IdOpcionTipo.ShouldBe("BEBIDA");
        opcion.IdArticulo.ShouldBe(6584);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void IdOpcionTipo_Vacio_LanzaExcepcion(string? tipoInvalido)
    {
        Should.Throw<ReglaNegocioException>(() => new OpcionElegida(tipoInvalido!, 6584));
    }

    [Fact]
    public void IdOpcionTipo_MayorA36Caracteres_LanzaExcepcion()
    {
        var tipoLargo = new string('A', 37);
        Should.Throw<ReglaNegocioException>(() => new OpcionElegida(tipoLargo, 6584));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void IdArticulo_MenorOIgualACero_LanzaExcepcion(int idArticuloInvalido)
    {
        Should.Throw<ReglaNegocioException>(() => new OpcionElegida("BEBIDA", idArticuloInvalido));
    }

    [Fact]
    public void Igualdad_PorValor()
    {
        var op1 = new OpcionElegida("bebida", 6584);
        var op2 = new OpcionElegida("BEBIDA", 6584);
        op1.ShouldBe(op2);
    }
}
