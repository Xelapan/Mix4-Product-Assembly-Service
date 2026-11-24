using mix4_product_assembly_service.Domain.Comun;
using mix4_product_assembly_service.Domain.EnsamblePos;
using Shouldly;
using Xunit;

namespace Domain.Tests.EnsambleCafeteria;

public class EncabezadoTests
{
    [Fact]
    public void Observacion_RecortaEspacios()
    {
        var obs = Observacion.De("  Almuerzo personal turno mañana  ");
        obs.Texto.ShouldBe("Almuerzo personal turno mañana");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Observacion_VaciaOEspacios_TextoEsNull(string? entrada)
    {
        var obs = Observacion.De(entrada);
        obs.Texto.ShouldBeNull();
    }

    [Fact]
    public void Observacion_MayorA500_LanzaExcepcion()
    {
        var textoLargo = new string('A', 501);
        Should.Throw<ReglaNegocioException>(() => Observacion.De(textoLargo));
    }

    [Theory]
    [InlineData(43, MotivoConsumo.ConsumoPersonal, "Consumo Personal")]
    [InlineData(46, MotivoConsumo.Capacitaciones, "Capacitaciones")]
    public void Motivo_ValoresPermitidos_CreaCorrectamente(int id, MotivoConsumo enumEsperado, string nombreEsperado)
    {
        var motivo = Motivo.De(id);
        motivo.Valor.ShouldBe(enumEsperado);
        motivo.Nombre.ShouldBe(nombreEsperado);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(44)]
    [InlineData(1)]
    public void Motivo_ValorNoPermitido_LanzaExcepcion(int idInvalido)
    {
        Should.Throw<ReglaNegocioException>(() => Motivo.De(idInvalido));
    }

    [Fact]
    public void BodegaDestino_MayorACero_CreaCorrectamente()
    {
        var destino = new BodegaDestino(70373);
        destino.IdEntidad.ShouldBe(70373);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void BodegaDestino_MenorOIgualACero_LanzaExcepcion(int idInvalido)
    {
        Should.Throw<ReglaNegocioException>(() => new BodegaDestino(idInvalido));
    }
}
